using System;
using System.IO;
using System.Reflection;
using UnityEditor;

namespace Game.EditorTools
{
    /// <summary>
    /// Sets the Game view to a 1080x1920 portrait size so the editor shows what a phone shows.
    /// Unity has no public API for this, so it goes through the editor's internals and simply
    /// reports failure if a future version changes them.
    /// </summary>
    public static class GameViewPortrait
    {
        private const string Label = "Phone portrait 1080x1920";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [MenuItem("Project/Game View Portrait")]
        public static void Apply()
        {
            try
            {
                var assembly = typeof(Editor).Assembly;
                var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes = singleton.GetProperty("instance", Any).GetValue(null, null);
                var groupType = sizesType.GetProperty("currentGroupType", Any).GetValue(sizes, null);
                var group = sizesType.GetMethod("GetGroup", Any).Invoke(sizes, new[] { groupType });

                var groupClass = group.GetType();
                int total = (int)groupClass.GetMethod("GetTotalCount", Any).Invoke(group, null);
                var getSize = groupClass.GetMethod("GetGameViewSize", Any);
                int index = -1;
                for (int i = 0; i < total; i++)
                {
                    var existing = getSize.Invoke(group, new object[] { i });
                    var text = (string)existing.GetType().GetProperty("baseText", Any).GetValue(existing, null);
                    if (text == Label) { index = i; break; }
                }

                if (index < 0)
                {
                    var sizeType = assembly.GetType("UnityEditor.GameViewSize");
                    var kindType = assembly.GetType("UnityEditor.GameViewSizeType");
                    var constructor = sizeType.GetConstructor(Any, null, new[] { kindType, typeof(int), typeof(int), typeof(string) }, null);
                    var size = constructor.Invoke(new object[] { Enum.Parse(kindType, "FixedResolution"), 1080, 1920, Label });
                    groupClass.GetMethod("AddCustomSize", Any).Invoke(group, new[] { size });
                    index = total;
                }

                var viewType = assembly.GetType("UnityEditor.GameView");
                var view = EditorWindow.GetWindow(viewType, false, null, false);
                viewType.GetProperty("selectedSizeIndex", Any).SetValue(view, index, null);
                view.Repaint();
                File.WriteAllText("Logs/dev-gameview.txt", "OK index=" + index + "\n");
            }
            catch (Exception e)
            {
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/dev-gameview.txt", "FAILED " + e + "\n");
            }
        }
    }
}
