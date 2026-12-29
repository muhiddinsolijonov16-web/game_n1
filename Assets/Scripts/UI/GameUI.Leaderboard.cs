using System.Text;
using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// GameUI'ning liderlar jadvali: eng yaxshi 20 o'yinchi va o'zingizning o'rningiz.
public sealed partial class GameUI
{
    private GameObject leadersPanel;
    private Text leadersText;

    private void BuildLeaders(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Liderlar oynasi", new Color(0.04f, 0.08f, 0.18f, 0.98f));
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        leadersPanel = dim.gameObject;

        Vector2 center = new Vector2(0.5f, 0.5f);
        Text title = CreateText(dim.rectTransform, "Sarlavha", 64, TextAnchor.MiddleCenter);
        title.text = "LIDERLAR";
        Place(title.rectTransform, center, new Vector2(0f, 760f), new Vector2(900f, 110f));

        leadersText = CreateText(dim.rectTransform, "Ro'yxat", 40, TextAnchor.UpperCenter);
        leadersText.supportRichText = true;
        Place(leadersText.rectTransform, center, new Vector2(0f, 40f), new Vector2(960f, 1280f));

        Button back = CreateButton(dim.rectTransform, "Orqaga", "Orqaga", SecondButtonColor, 44, () => leadersPanel.SetActive(false));
        Place((RectTransform)back.transform, center, new Vector2(0f, -720f), new Vector2(520f, 110f));
        leadersPanel.SetActive(false);
    }

    private async void OnLeaders()
    {
        leadersPanel.SetActive(true);
        leadersPanel.transform.SetAsLastSibling(); // profil oynasining ustida tursin
        leadersText.text = "Yuklanmoqda...";

        ProfileState me = await ProfileApi.Load(GameSession.ServerUrl, GameSession.Token);
        string table = await ProfileApi.Leaderboard(GameSession.ServerUrl, GameSession.Token);
        if (this == null) return;

        if (me == null || table == null)
        {
            leadersText.text = "Serverga ulanib bo'lmadi";
            return;
        }

        var text = new StringBuilder();
        bool listed = false;
        foreach (string line in table.Split('\n'))
        {
            string[] cells = line.Split('\t');
            if (cells.Length != 4) continue;

            string row = cells[0] + ". " + cells[2] + "  -  " + cells[3];
            if (cells[1] == me.Id.ToString())
            {
                listed = true;
                row = "<color=#FFD24A>" + row + "</color>";
                if (int.Parse(cells[0]) > 20) text.Append("...\n");
            }
            text.Append(row).Append('\n');
        }

        if (table.Length == 0) text.Append("Hali online o'yin o'ynalmagan");
        else if (!listed) text.Append("\nJadvalga kirish uchun online o'ynang");
        leadersText.text = text.ToString();
    }
}
