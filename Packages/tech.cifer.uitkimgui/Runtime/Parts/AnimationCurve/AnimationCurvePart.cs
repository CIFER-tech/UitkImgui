using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class AnimationCurvePart : ValuePart<AnimationCurve, string>
    {
        private const float PreviewPadding = 4f;
        private const int MinEditableKeyCount = 2;

        private readonly VisualElement canvas;
        private readonly CurveEditor editor;
        private readonly AnchoredOverlay editorOverlay;
        // ドラッグでは、編集のたびに Refresh が呼ばれるので、キーの数が変わったときだけ、文字列を作る
        private int lastKeyCount = -1;

        internal AnimationCurvePart(Bindable<string> label, AnimationCurve initialCurve)
            : base("AnimationCurve", label, initialCurve)
        {
            canvas = Root.Q("canvas");
            canvas.generateVisualContent += DrawCurve;
            canvas.RegisterCallback<PointerDownEvent>(OnPreviewPointerDown);

            editorOverlay = new AnchoredOverlay(Root.Q("editor"), canvas, Root) { CanStayOpenOnWheelInside = true };
            editor = new CurveEditor(
                Root.Q("editor-canvas"), Root.Q<FloatField>("time"), Root.Q<FloatField>("value"), Value, editorOverlay);
            Disposable.Create(editorOverlay.Close).AddTo(Disposables);
            editor.AddTo(Disposables);
            Value.Subscribe(_ => Refresh()).AddTo(Disposables);

            // 開いた編集パネルは Root の外にあり、Visible と Interactable が掛かる対象から外れるので、閉じる
            Visible.CombineLatest(Interactable, (isVisible, isInteractable) => isVisible && isInteractable)
                .Subscribe(isAvailable =>
                {
                    if (!isAvailable)
                    {
                        editorOverlay.Close();
                    }
                })
                .AddTo(Disposables);
        }

        // AnimationCurve を同じインスタンスのまま書き換えたときは、Value が通知されないので自分で呼ぶ
        public void Refresh()
        {
            var curve = Value.Value;
            var keyCount = curve != null ? curve.length : 0;
            if (keyCount != lastKeyCount)
            {
                lastKeyCount = keyCount;
                SetCurrent(keyCount + " keys");
            }
            canvas.MarkDirtyRepaint();
            editor.Refresh();
        }

        private void OnPreviewPointerDown(PointerDownEvent evt)
        {
            var curve = Value.Value;
            if (evt.button != 0 || curve == null || curve.length < MinEditableKeyCount)
            {
                return;
            }

            if (!editorOverlay.IsOpen)
            {
                editor.Open();
            }
            editorOverlay.Toggle();
        }

        private void DrawCurve(MeshGenerationContext context)
        {
            var curve = Value.Value;
            var area = canvas.contentRect;
            if (curve == null || curve.length < MinEditableKeyCount
                || area.width <= PreviewPadding * 2f || area.height <= PreviewPadding * 2f)
            {
                return;
            }

            CurvePainter.Draw(context.painter2D, curve, CurveViewport.Fit(curve, area, PreviewPadding), isGridVisible: false);
        }
    }
}
