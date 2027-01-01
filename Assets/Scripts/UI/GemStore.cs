using System;
using System.Collections.Generic;
using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.Purchasing;

// Olmosni pulga sotib olish (Google Play, Unity In-App Purchasing 5).
// Tartib: Google pulni oladi -> server xaridni Google'dan tekshiradi -> olmos qo'shiladi -> xarid tasdiqlanadi.
// Tasdiqlanmagan xarid yo'qolmaydi: o'yin qayta ochilganda yoki do'konga kirilganda yana tekshiriladi.
public static class GemStore
{
    private static StoreController store;
    private static bool connecting;
    private static bool ready;

    // hali tasdiqlanmagan xaridlar (kalit -> buyurtma) va hozir serverda tekshirilayotganlari
    private static readonly Dictionary<string, PendingOrder> waiting = new Dictionary<string, PendingOrder>();
    private static readonly HashSet<string> checking = new HashSet<string>();

    /// <summary>Do'konda ko'rsatiladigan xabar (o'zbekcha kalit, L.T bilan tarjima qilinadi).</summary>
    public static string Message { get; private set; } = string.Empty;

    /// <summary>Narx kelganda, xabar yoki balans o'zgarganda chaqiriladi.</summary>
    public static event Action Changed;

    // Editor'da "domain reload" o'chiq bo'lsa ham har Play toza boshlanadi
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        store = null;
        connecting = false;
        ready = false;
        waiting.Clear();
        checking.Clear();
        Message = string.Empty;
        Changed = null;
    }

    public static async void Init()
    {
        if (connecting || ready) return;
        connecting = true;
        try
        {
            if (store == null)
            {
                store = UnityIAPServices.StoreController();
                store.OnStoreConnected += OnConnected;
                store.OnStoreDisconnected += OnDisconnected;
                store.OnProductsFetched += OnProducts;
                store.OnProductsFetchFailed += OnProductsFailed;
                store.OnPurchasesFetched += OnPurchasesFetched;
                store.OnPurchasesFetchFailed += OnPurchasesFailed;
                store.OnPurchasePending += OnPending;
                store.OnPurchaseConfirmed += OnConfirmed;
                store.OnPurchaseFailed += OnFailed;
                store.OnPurchaseDeferred += OnDeferred;
            }
            await store.Connect();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Do'konga ulanib bo'lmadi: " + e.Message);
        }
        finally { connecting = false; }
    }

    /// <summary>Paket narxi (masalan "12 000 UZS"); hali kelmagan bo'lsa null.</summary>
    public static string PriceOf(int pack)
    {
        Product product = Find(pack);
        return product == null ? null : product.metadata.localizedPriceString;
    }

    public static void Buy(int pack)
    {
        Product product = Find(pack);
        if (product == null || !product.availableToPurchase)
        {
            Message = "Do'kon hozir mavjud emas";
            Init();
            return;
        }
        Message = "Kutilmoqda...";
        store.PurchaseProduct(product);
    }

    /// <summary>Tekshirilmay qolgan xaridlarni qayta serverga yuboradi.</summary>
    public static void Retry()
    {
        Message = string.Empty;
        if (!ready)
        {
            Init();
            return;
        }
        foreach (PendingOrder order in new List<PendingOrder>(waiting.Values))
            Redeem(order);
    }

    private static Product Find(int pack)
    {
        if (!ready) return null;
        foreach (Product product in store.GetProducts())
            if (product.definition.id == Economy.GemProducts[pack])
                return product;
        return null;
    }

    private static void OnConnected()
    {
        var products = new List<ProductDefinition>();
        foreach (string id in Economy.GemProducts)
            products.Add(new ProductDefinition(id, ProductType.Consumable));
        store.FetchProducts(products);
    }

    private static void OnDisconnected(StoreConnectionFailureDescription failure)
    {
        ready = false;
        Debug.LogWarning("Do'kon uzildi: " + failure.Message);
        Changed?.Invoke();
    }

    private static void OnProducts(List<Product> products)
    {
        ready = true;
        // oldin to'langan, lekin tasdiqlanmagan xaridlar OnPending orqali qaytadi
        store.FetchPurchases();
        Changed?.Invoke();
    }

    private static void OnProductsFailed(ProductFetchFailed failure)
    {
        Debug.LogWarning("Mahsulotlar olinmadi: " + failure.FailureReason);
    }

    // tasdiqlanmagan xaridlar OnPending'ga keladi, bu yerda qo'shimcha ish yo'q
    private static void OnPurchasesFetched(Orders orders) { }

    private static void OnPurchasesFailed(PurchasesFetchFailureDescription failure)
    {
        Debug.LogWarning("Eski xaridlar olinmadi");
    }

    private static void OnPending(PendingOrder order) => Redeem(order);

    // Serverga tekshirtiradi. Faqat olmos hisobga tushgandan keyin ConfirmPurchase chaqiriladi
    private static async void Redeem(PendingOrder order)
    {
        // Google Play'da TransactionID = xarid kaliti (purchase token)
        string token = order.Info.TransactionID;
        string product = ProductOf(order);
        if (string.IsNullOrEmpty(token) || product == null) return;

        waiting[token] = order;
        if (!checking.Add(token)) return;
        try
        {
            int status = await PlayerProfile.RedeemPurchase(product, token);
            if (status == 200)
            {
                waiting.Remove(token);
                store.ConfirmPurchase(order);
                Message = "Olmos qo'shildi!";
                GameAudio.Play("coin");
            }
            else if (status == 202) Message = "To'lov kutilmoqda. Olmos keyinroq qo'shiladi";
            // 409: tasdiqlanmaydi. Tasdiqlanmagan pulni Google o'zi qaytaradi
            else if (status == 409) Message = "Xarid tasdiqlanmadi";
            else Message = "Xaridni tekshirib bo'lmadi, keyinroq qo'shiladi";
        }
        catch (Exception e)
        {
            Debug.LogWarning("Xarid tekshirilmadi: " + e.Message);
            Message = "Xaridni tekshirib bo'lmadi, keyinroq qo'shiladi";
        }
        finally
        {
            checking.Remove(token);
            Changed?.Invoke();
        }
    }

    private static string ProductOf(Order order)
    {
        var items = order.CartOrdered.Items();
        return items.Count > 0 ? items[0].Product.definition.id : null;
    }

    private static void OnConfirmed(Order order)
    {
        // tasdiqlash o'xshamasa, keyingi ishga tushishda xarid yana keladi (server ikki marta bermaydi)
        if (order is FailedOrder failed) Debug.LogWarning("Xarid tasdiqlanmadi: " + failed.Details);
    }

    private static void OnFailed(FailedOrder order)
    {
        Debug.LogWarning("Xarid bo'lmadi: " + order.FailureReason + " " + order.Details);
        Message = order.FailureReason == PurchaseFailureReason.UserCancelled ? "Xarid bekor qilindi" : "Xarid amalga oshmadi";
        Changed?.Invoke();
    }

    private static void OnDeferred(DeferredOrder order)
    {
        Message = "To'lov kutilmoqda. Olmos keyinroq qo'shiladi";
        Changed?.Invoke();
    }
}
