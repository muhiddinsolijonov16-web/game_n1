using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// GameUI'ning profil oynasi: ism, o'yinlar va g'alabalar soni.
public sealed partial class GameUI
{
    private GameObject accountPanel;
    private InputField nameInput;
    private Text profileText;
    private Button saveName;

    private void BuildAccountButton(RectTransform area)
    {
        Button open = CreateButton(area, "Profil tugmasi", "Profil", SecondButtonColor, 40, OnAccount);
        Place((RectTransform)open.transform, new Vector2(0.5f, 0f), new Vector2(0f, 730f), new Vector2(300f, 90f));
    }

    private void BuildAccount(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Profil oynasi", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        accountPanel = dim.gameObject;

        Vector2 center = new Vector2(0.5f, 0.5f);
        Text title = CreateText(dim.rectTransform, "Sarlavha", 72, TextAnchor.MiddleCenter);
        title.text = "PROFIL";
        Place(title.rectTransform, center, new Vector2(0f, 420f), new Vector2(800f, 120f));

        Image box = CreateImage(dim.rectTransform, "Ism maydoni", SecondButtonColor);
        box.raycastTarget = true;
        Place(box.rectTransform, center, new Vector2(0f, 250f), new Vector2(640f, 120f));
        Text typed = CreateText(box.rectTransform, "Ism", 52, TextAnchor.MiddleCenter);
        typed.supportRichText = false;
        Stretch(typed.rectTransform, Vector2.zero, Vector2.one);
        nameInput = box.gameObject.AddComponent<InputField>();
        nameInput.textComponent = typed;
        nameInput.characterLimit = 16;

        profileText = CreateText(dim.rectTransform, "Statistika", 46, TextAnchor.MiddleCenter);
        Place(profileText.rectTransform, center, new Vector2(0f, 20f), new Vector2(900f, 260f));

        saveName = CreateButton(dim.rectTransform, "Saqlash", "Ismni saqlash", ButtonColor, 44, OnSaveName);
        Place((RectTransform)saveName.transform, center, new Vector2(0f, -200f), new Vector2(520f, 110f));

        Button back = CreateButton(dim.rectTransform, "Orqaga", "Orqaga", SecondButtonColor, 44, () => accountPanel.SetActive(false));
        Place((RectTransform)back.transform, center, new Vector2(0f, -340f), new Vector2(520f, 110f));
        Button leaders = CreateButton(dim.rectTransform, "Liderlar", "Liderlar jadvali", SecondButtonColor, 44, OnLeaders);
        Place((RectTransform)leaders.transform, center, new Vector2(0f, -480f), new Vector2(520f, 110f));
        BuildLeaders(canvas);
        Button friends = CreateButton(dim.rectTransform, "Do'stlar", "Do'stlar", SecondButtonColor, 44, OnFriends);
        Place((RectTransform)friends.transform, center, new Vector2(0f, -620f), new Vector2(520f, 110f));
        BuildFriends(canvas);
        accountPanel.SetActive(false);
    }

    private async void OnAccount()
    {
        accountPanel.SetActive(true);
        nameInput.text = string.Empty;
        profileText.text = "Yuklanmoqda...";
        saveName.interactable = false;
        ProfileState data = await ProfileApi.Load(GameSession.ServerUrl, GameSession.Token);
        if (this == null) return; // javob kelguncha o'yin yopilgan

        saveName.interactable = true;
        if (data == null) profileText.text = "Serverga ulanib bo'lmadi";
        else ShowAccount(data);
    }

    private async void OnSaveName()
    {
        string name = nameInput.text.Trim();
        profileText.text = "Saqlanmoqda...";
        saveName.interactable = false;
        ProfileReply reply = await ProfileApi.Rename(GameSession.ServerUrl, GameSession.Token, name);
        if (this == null) return;

        saveName.interactable = true;
        if (reply.State != null) ShowAccount(reply.State);
        else
            profileText.text = reply.Status == 0 ? "Serverga ulanib bo'lmadi"
                : reply.Status == 400 ? "Ism 3-16 ta belgi bo'lsin\n(harf, raqam, bo'shliq, _ yoki ')"
                : "Serverda xato, keyinroq urinib ko'ring";
    }

    private void ShowAccount(ProfileState data)
    {
        nameInput.text = data.Name;
        profileText.text = "ID: " + data.Id + "\nReyting: " + data.Rating
            + "\nOnline o'yinlar: " + data.Games + "\nG'alabalar: " + data.Wins;
    }
}
