using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

namespace BullyingGame.UI
{
    public class StoryOverlay : MonoBehaviour
    {
        public static StoryOverlay Current { get; private set; }
        public static int DismissedFrame { get; private set; } = -1;
        public RectTransform Content { get; private set; }
        public TMP_Text Body { get; private set; }
        private Action dismissed;
        private InputAction cancel;
        public static StoryOverlay Show(string title, string body, string[] labels, Action<int> clicked, Action onDismiss = null)
        {
            var view = Open(onDismiss);
            var card = DialogCard.Build((RectTransform)view.transform, title, body, labels, clicked);
            view.Content = card.Content;
            view.Body = card.Body;
            return view;
        }

        /// <summary>An empty dimmed screen for a card that lays out its own content.</summary>
        internal static StoryOverlay Open(Action onDismiss = null)
        {
            if (Current != null) Current.Dismiss();
            var root = new GameObject("StoryOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(StoryOverlay));
            var view = root.GetComponent<StoryOverlay>();
            view.Activate(onDismiss);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
            DialogCard.Backdrop(root.transform);
            return view;
        }

        public static StoryOverlay ShowPrefab(StoryOverlay prefab, Action onDismiss = null)
        {
            if (Current != null) Current.Dismiss();
            var view = Instantiate(prefab);
            view.Activate(onDismiss);
            return view;
        }

        private void Activate(Action onDismiss)
        {
            Current = this;
            dismissed = onDismiss;
            cancel = new InputAction("ClosePanel",InputActionType.Button,"<Keyboard>/escape");
            cancel.AddBinding("<Gamepad>/buttonEast");
            cancel.performed += _ => Dismiss();
            cancel.Enable();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        public void Dismiss()
        {
            if(Current!=this) return; Current=null; DismissedFrame=Time.frameCount;
            cancel?.Disable(); var callback=dismissed; dismissed=null; Destroy(gameObject); callback?.Invoke();
        }
        public static RectTransform Rect(Transform parent,string name,Vector2 pos,Vector2 size)
        {
            var g = new GameObject(name,typeof(RectTransform)); g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
        }
        public static TMP_Text Text(Transform parent,string name,string value,Vector2 pos,Vector2 size,float font=26)
        {
            var r=Rect(parent,name,pos,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=TMP_Settings.defaultFontAsset;t.text=value;t.fontSize=font;t.color=new Color(.93f,.97f,.98f);t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;
        }
        public static Button Button(Transform parent,string label,Vector2 pos,Vector2 size,Action action)
        {
            var r=Rect(parent,label,pos,size);var image=r.gameObject.AddComponent<Image>();image.color=new Color(.10f,.25f,.28f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
            var colors=b.colors;colors.highlightedColor=new Color(.55f,.9f,.8f);colors.selectedColor=new Color(.55f,.9f,.8f);b.colors=colors;
            r.gameObject.AddComponent<UICornerSelectIndicator>();
            var t=Text(r,"Label",label,Vector2.zero,size-new Vector2(16,8),22);t.alignment=TextAlignmentOptions.Center;b.onClick.AddListener(()=>action?.Invoke());return b;
        }
        private void OnDestroy() { cancel?.Dispose();if(Current==this)Current=null; }
    }
}
