using R3;

namespace UitkImgui.R3
{
    // 購読で source へ書くと、source が丸めた値を入れ子で通知したあとに、外側の通知が丸める前の値を配る。
    // そのため、通知の前に source へ書き、丸めた後の値に差し替える
    internal sealed class SyncedReactiveProperty<T> : ReactiveProperty<T>
    {
        private UiValue<T> source;

        internal SyncedReactiveProperty(UiValue<T> source) : base(source.Value)
        {
            this.source = source;
        }

        internal void StopWritingSource()
        {
            source = null;
        }

        protected override void OnValueChanging(ref T value)
        {
            // 基底のコンストラクタから呼ばれる時点では、source は null
            if (source == null)
            {
                return;
            }
            source.Value = value;
            value = source.Value;
        }
    }
}
