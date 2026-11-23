using UnityEngine;

namespace UitkImgui
{
    // 渡された AnimationCurve は書き換えず、編集したコピーを返す。
    // ドラッグ中も、ポインタの移動のたびにコピーが確保されるが、Value へ新しいインスタンスを入れて通知する仕様なので、避けられない
    internal static class CurveKeyEditing
    {
        private const float MinKeyGap = 1e-4f;
        // これを下回ると、カーブとして編集も描画もできない
        internal const int MinKeyCount = 2;

        // 隣のキーと time が重なる位置へは動かせないので、そのときは value だけ変える。
        // 数値欄に入力された NaN や Infinity は、カーブを壊し、隣との距離の比較もすり抜けるので、元の値を保つ
        internal static AnimationCurve MoveKey(AnimationCurve curve, int index, float time, float value, out int newIndex)
        {
            var copy = Copy(curve);
            var key = copy[index];
            if (!float.IsFinite(time) || !IsFarFromOtherKeys(copy, index, time))
            {
                time = key.time;
            }
            if (!float.IsFinite(value))
            {
                value = key.value;
            }
            key.time = time;
            key.value = value;
            newIndex = copy.MoveKey(index, key);
            // Unity は、独自の基準で移動を断り、-1 を返すことがある。選択が外れてドラッグが終わらないよう、同じ番号のまま返す
            if (newIndex < 0)
            {
                newIndex = index;
            }
            return copy;
        }

        // 他のキーに近すぎる time には置けず、newIndex は -1 になる。
        // Unity の AddKey は、同じ time でなければ足すが、近すぎると MoveKey で動かせなくなるので、同じ基準で断る
        internal static AnimationCurve AddKey(AnimationCurve curve, float time, float value, out int newIndex)
        {
            var copy = Copy(curve);
            // 領域が余白より小さいときの座標変換は NaN を返し、NaN は、距離の比較をすり抜けるので、ここで断る
            var isPlaceable = float.IsFinite(time) && float.IsFinite(value) && IsFarFromOtherKeys(copy, -1, time);
            if (!isPlaceable)
            {
                newIndex = -1;
                return copy;
            }

            newIndex = copy.AddKey(time, value);
            if (newIndex >= 0)
            {
                copy.SmoothTangents(newIndex, 0f);
            }
            return copy;
        }

        internal static bool CanRemoveKey(AnimationCurve curve)
        {
            return curve.length > MinKeyCount;
        }

        internal static AnimationCurve RemoveKey(AnimationCurve curve, int index)
        {
            var copy = Copy(curve);
            if (CanRemoveKey(copy))
            {
                copy.RemoveKey(index);
            }
            return copy;
        }

        // isLinked のときは、反対側も同じ傾きにして、キーの前後をなめらかにつなぐ
        // ドラッグ中に領域が余白より小さくなると、傾きが NaN や Infinity になり、カーブを壊すので、そのときは変えない
        internal static AnimationCurve SetTangent(AnimationCurve curve, int index, CurveTangentSide side, float slope, bool isLinked)
        {
            var copy = Copy(curve);
            if (!float.IsFinite(slope))
            {
                return copy;
            }

            var keys = copy.keys;
            var key = keys[index];
            if (side == CurveTangentSide.In || isLinked)
            {
                key.inTangent = slope;
            }
            if (side == CurveTangentSide.Out || isLinked)
            {
                key.outTangent = slope;
            }
            keys[index] = key;
            copy.keys = keys;
            return copy;
        }

        private static AnimationCurve Copy(AnimationCurve curve)
        {
            return new AnimationCurve(curve.keys)
            {
                preWrapMode = curve.preWrapMode,
                postWrapMode = curve.postWrapMode,
            };
        }

        private static bool IsFarFromOtherKeys(AnimationCurve curve, int index, float time)
        {
            for (var i = 0; i < curve.length; i++)
            {
                if (i != index && Mathf.Abs(curve[i].time - time) < MinKeyGap)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
