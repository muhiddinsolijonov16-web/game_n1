using System.Text;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Liderlar jadvali: eng yaxshi 20 o'yinchi va o'zingizning o'rningiz.
public sealed partial class GameUI
{
    private GameObject leadersPanel;
    private Text leadersText;

    private void BuildLeaders()
    {
        RectTransform w = Overlay("Liderlar oynasi", L.T("LIDERLAR"), out leadersPanel);

        Image box = UIKit.Panel(w, "panel");
        UIKit.Top(box.rectTransform, 0f, 830f, 980f, 1240f);
        leadersText = UIKit.Label(box.transform, "", 40, TextAnchor.UpperCenter);
        UIKit.Stretch(leadersText.rectTransform, 40f, 30f, 40f, 40f);

        Button back = UIKit.TextButton(w, "btn_dark", L.T("Orqaga"), 44, () => leadersPanel.SetActive(false));
        UIKit.Top((RectTransform)back.transform, 0f, 1550f, 520f, 120f);
        leadersPanel.SetActive(false);
    }

    private async void OnLeaders()
    {
        leadersPanel.SetActive(true);
        leadersPanel.transform.SetAsLastSibling();
        leadersText.text = L.T("Yuklanmoqda...");

        var me = await ProfileApi.Load(GameSession.ServerUrl, GameSession.Token);
        string table = await ProfileApi.Leaderboard(GameSession.ServerUrl, GameSession.Token);
        if (this == null) return;

        if (me == null || table == null)
        {
            leadersText.text = L.T("Serverga ulanib bo'lmadi");
            return;
        }

        var text = new StringBuilder();
        bool listed = false;
        foreach (string line in table.Split('\n'))
        {
            string[] cells = line.Split('\t');
            if (cells.Length != 4) continue;

            string row = cells[0] + ". " + cells[2].Replace("<", "").Replace(">", "") + "  -  " + cells[3];
            if (cells[1] == me.Id.ToString())
            {
                listed = true;
                row = "<color=#FFD24A>" + row + "</color>";
                if (int.Parse(cells[0]) > 20) text.Append("...\n");
            }
            text.Append(row).Append('\n');
        }

        if (table.Length == 0) text.Append(L.T("Hali online o'yin o'ynalmagan"));
        else if (!listed) text.Append("\n" + L.T("Jadvalga kirish uchun online o'ynang"));
        leadersText.text = text.ToString();
    }
}
