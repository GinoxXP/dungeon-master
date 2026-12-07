using System.Reflection;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Tests
{
    internal static class UiTestUtils
    {
        private static readonly MethodInfo InvokeMethod = typeof(Clickable).GetMethod(
            "Invoke", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(EventBase) }, null);

        /// <summary>
        /// Нажатие кнопки без панели: дерево в EditMode-тесте не привязано к панели и не получает
        /// события указателя, поэтому вызываем обработчик Clickable напрямую.
        /// </summary>
        public static void Click(Button button)
        {
            NUnit.Framework.Assert.That(InvokeMethod, NUnit.Framework.Is.Not.Null, "Clickable.Invoke(EventBase) not found");
            using (var evt = ClickEvent.GetPooled())
            {
                InvokeMethod.Invoke(button.clickable, new object[] { evt });
            }
        }
    }
}
