using Game.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Qurol kartasini barmoq bilan sudrab nishonga tashlash
public class WeaponDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private GameSession session;
    private PlayerProfile.Weapon weapon;
    private Button button;
    private Image ghost;

    public void Init(GameSession owner, PlayerProfile.Weapon type)
    {
        session = owner;
        weapon = type;
        button = GetComponent<Button>();
    }

    public void OnPointerDown(PointerEventData data) { session.WeaponDragging = true; }

    public void OnPointerUp(PointerEventData data) { session.WeaponDragging = false; }

    public void OnBeginDrag(PointerEventData data)
    {
        if (!button.interactable) return;
        session.Disarm();

        var go = new GameObject("Nishon", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(GetComponentInParent<Canvas>().transform, false);
        ghost = go.GetComponent<Image>();
        ghost.sprite = GetComponent<Image>().sprite;
        ghost.raycastTarget = false;
        ghost.rectTransform.sizeDelta = ((RectTransform)transform).sizeDelta * 0.6f;
        OnDrag(data);
    }

    // Nishon to'g'ri bo'lsa yashil, noto'g'ri bo'lsa qizil ko'rinadi
    public void OnDrag(PointerEventData data)
    {
        if (ghost == null) return;

        ghost.rectTransform.position = data.position;
        int from, to;
        string reason;
        bool ok = session.TryAim(weapon, data.position, out from, out to, out reason);
        ghost.color = ok ? new Color(0.5f, 1f, 0.5f, 0.9f) : new Color(1f, 0.4f, 0.4f, 0.75f);
    }

    public void OnEndDrag(PointerEventData data)
    {
        session.WeaponDragging = false;
        if (ghost == null) return;

        Remove();
        session.Fire(weapon, data.position);
    }

    private void OnDisable()
    {
        if (session != null) session.WeaponDragging = false;
        Remove();
    }

    private void Remove()
    {
        if (ghost != null) Destroy(ghost.gameObject);
        ghost = null;
    }
}