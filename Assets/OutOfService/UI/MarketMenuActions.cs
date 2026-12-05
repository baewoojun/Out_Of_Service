using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OutOfService
{
    internal static class MarketMenuActions
    {
        internal static Button AddAfter(Button reference, string name, string label, Action action)
        {
            var item = UnityEngine.Object.Instantiate(reference, reference.transform.parent, false);
            item.name = name;
            item.transform.SetSiblingIndex(reference.transform.GetSiblingIndex() + 1);
            item.GetComponentInChildren<TMP_Text>(true).text = label;
            item.onClick = new Button.ButtonClickedEvent();
            item.onClick.AddListener(() => action());
            return item;
        }
    }
}
