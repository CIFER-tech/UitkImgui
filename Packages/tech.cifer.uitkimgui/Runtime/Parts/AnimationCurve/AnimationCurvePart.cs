using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace UitkImgui
{
    public sealed class AnimationCurvePart : ValuePart<AnimationCurve, string>
    {
        // 左右は、線を枠の端まで届かせるため 0
        private static readonly Vector2 PreviewPadding = new(0f, 4f);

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
            Visible.AsObservable().CombineLatest(Interactable.AsObservable(), (isVisible, isInteractable) => isVisible && isInteractable)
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
            // 開いている間に、編集できないカーブへ替わったら、空のキャンバスと無効な欄を残さず、閉じる
            if (editorOverlay.IsOpen && keyCount < CurveKeyEditing.MinKeyCount)
            {
                editorOverlay.Close();
            }
            canvas.MarkDirtyRepaint();
            editor.Refresh();
        }

        private void OnPreviewPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0)
            {
                return;
            }

            // 編集できないカーブへ替わったパネルも、プレビューで閉じられるよう、閉じる側は、キーの数を確かめずに通す
            if (editorOverlay.IsOpen)
            {
                editorOverlay.Close();
                return;
            }

            var curve = Value.Value;
            if (curve == null || curve.length < CurveKeyEditing.MinKeyCount)
            {
                return;
            }
            editor.Open();
            editorOverlay.Open();
        }

        private void DrawCurve(MeshGenerationContext context)
        {
            var curve = Value.Value;
            var area = canvas.contentRect;
            if (curve == null || curve.length < CurveKeyEditing.MinKeyCount
                || area.width <= PreviewPadding.x * 2f || area.height <= PreviewPadding.y * 2f)
            {
                return;
            }

            CurvePainter.Draw(context.painter2D, curve, CurveViewport.Fit(curve, area, PreviewPadding), isGridVisible: false);
        }
    }
}
