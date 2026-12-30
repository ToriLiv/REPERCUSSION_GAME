using System.Collections.Generic;

namespace Repercusion
{
    //--room name shown once per run on the scroll at the bottom: "I · La ambición"
    public static class RoomTitle
    {
        public const float Duration = 2.8f;   //--rooms wait this long before their own messages

        private static readonly HashSet<string> shown = new HashSet<string>();

        //--back at the menu: a new run shows the names again
        public static void ResetShown() { shown.Clear(); }

        public static void Show(string number, string title)
        {
            if (!shown.Add(number)) return;   //--a retry doesn't repeat it
            QuoteScroll.Show("<size=65%>" + number + "</size>\n<i>" + title + "</i>", Duration);
        }
    }
}
