using UnityEngine;
using UnityEngine.UI;

namespace MathVault
{
    internal sealed class VaultRunPanel
    {
        static readonly Color NormalText = new Color32(186,255,208,255);
        static readonly Color WarningText = new Color32(255,206,115,255);
        static readonly Color AlarmText = new Color32(255,138,130,255);
        static readonly Color Background = new Color32(18,25,30,255);
        static readonly Color AlarmBackground = new Color32(63,22,24,255);
        readonly GameObject panel;
        readonly Image background;
        readonly Text headline, detail;

        internal VaultRunPanel(Transform room)
        {
            panel = new GameObject("Vault security display", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(room, false);
            rect.localPosition = new Vector3(0,2.22f,1.39f);
            rect.localScale = Vector3.one * .0025f;
            rect.sizeDelta = new Vector2(640,110);
            panel.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            background = new GameObject("Display background", typeof(Image)).GetComponent<Image>();
            background.transform.SetParent(rect,false);
            background.rectTransform.sizeDelta = rect.sizeDelta;
            background.raycastTarget = false;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            headline = AddText(rect,font,"Timer or lockout",44,22);
            detail = AddText(rect,font,"Misses or retry instructions",27,-26);
            Hide();
        }

        internal void Hide() => panel.SetActive(false);

        internal void UpdateCountdown(int seconds, int wrongAnswers, int wrongLimit)
        {
            panel.SetActive(true);
            background.color = Background;
            headline.color = seconds <= 30 ? WarningText : NormalText;
            headline.text = $"{seconds / 60:00}:{seconds % 60:00}";
            detail.text = $"WRONG ANSWERS  {wrongAnswers}/{wrongLimit}";
        }

        internal void ShowLockout(string reason)
        {
            background.color = AlarmBackground;
            headline.color = AlarmText;
            headline.text = "SECURITY LOCKOUT";
            detail.text = $"{reason}   |   PRESS SUBMIT TO RETRY";
        }

        static Text AddText(RectTransform parent, Font font, string name, int size, float y)
        {
            var text = new GameObject(name, typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent,false);
            text.rectTransform.sizeDelta = new Vector2(616,54);
            text.rectTransform.anchoredPosition = new Vector2(0,y);
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
