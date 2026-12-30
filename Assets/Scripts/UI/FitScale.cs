using UnityEngine;

/// <summary>Oyna ekranga sig'masa (past yoki kichik ekran), butunligicha kichraytiradi.</summary>
public sealed class FitScale : MonoBehaviour
{
    private void OnEnable() => Apply();

    private void LateUpdate() => Apply();

    private void Apply()
    {
        var rect = (RectTransform)transform;
        var parent = rect.parent as RectTransform;
        if (parent == null) return;

        Vector2 room = parent.rect.size;
        Vector2 size = rect.sizeDelta;
        if (room.x <= 0f || room.y <= 0f || size.x <= 0f || size.y <= 0f) return;

        float scale = Mathf.Min(1f, room.x / size.x, room.y / size.y);
        rect.localScale = new Vector3(scale, scale, 1f);
    }
}
