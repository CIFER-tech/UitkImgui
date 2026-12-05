using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace UitkImgui
{
    internal sealed class WindowStateStore : IDisposable
    {
        private readonly string filePath;
        private readonly Dictionary<string, WindowState> statesByKey = new();
        private readonly double saveDelaySeconds;
        private readonly Dictionary<UIWindow, IDisposable> subscriptionsByWindow = new();
        private bool hasUnsavedChanges;
        private bool isSaveScheduled;
        private double saveAtSeconds;

        internal WindowStateStore(string filePath, TimeSpan saveDelay)
        {
            this.filePath = filePath;
            saveDelaySeconds = saveDelay.TotalSeconds;
            Load();
        }

        internal void Attach(UIWindow window)
        {
            if (statesByKey.TryGetValue(window.Key, out var state))
            {
                var bounds = new Rect(state.x, state.y, state.width, state.height);
                if (state.isVisibilityUndecided)
                {
                    window.SetBounds(bounds);
                }
                else
                {
                    window.RestoreState(bounds, state.isVisible);
                }
            }

            Action onBoundsChanged = () =>
            {
                var isVisibilityUndecided = !statesByKey.TryGetValue(window.Key, out var saved) || saved.isVisibilityUndecided;
                OnWindowChanged(window, isVisibilityUndecided);
            };
            Action<bool> onVisibilityChanged = _ =>
            {
                if (!window.IsApplyingDefaultVisibility)
                {
                    OnWindowChanged(window, false);
                }
            };
            window.BoundsChanged += onBoundsChanged;
            window.IsVisible.Changed += onVisibilityChanged;
            subscriptionsByWindow.Add(window, new DisposableAction(() =>
            {
                window.BoundsChanged -= onBoundsChanged;
                window.IsVisible.Changed -= onVisibilityChanged;
            }));
            // 破棄された窓を、参照し続けない
            window.Disposed += disposed => subscriptionsByWindow.Remove(disposed);
        }

        // 操作のたびに書かず、止まってから 1 回だけ書く。
        // 一時停止のメニューなどで timeScale が 0 でも保存が進むよう、nowSeconds には実時間を渡す
        internal void Tick(double nowSeconds)
        {
            if (!isSaveScheduled || nowSeconds < saveAtSeconds)
            {
                return;
            }
            // 保存に失敗しても毎フレームやり直さず、次の変更を待つ
            isSaveScheduled = false;
            Save();
        }

        public void Dispose()
        {
            foreach (var subscription in subscriptionsByWindow.Values)
            {
                subscription.Dispose();
            }
            subscriptionsByWindow.Clear();
            if (hasUnsavedChanges)
            {
                Save();
            }
        }

        internal void SaveIfChanged()
        {
            if (hasUnsavedChanges)
            {
                Save();
            }
        }

        internal void Save()
        {
            var file = new WindowStateFile();
            file.windows.AddRange(statesByKey.Values);
            var temporaryPath = filePath + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                // 書き込み中に中断しても、元のファイルを壊さないよう、一時ファイルを経由する
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(file, true));
                if (File.Exists(filePath))
                {
                    File.Replace(temporaryPath, filePath, null);
                }
                else
                {
                    File.Move(temporaryPath, filePath);
                }
                hasUnsavedChanges = false;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"UitkImgui: ウィンドウの状態を保存できない ({filePath}): {exception.Message}");
                DeleteTemporaryFile(temporaryPath);
            }
        }

        // 途中まで書いた一時ファイルを残さない。消せなくても、次の保存で上書きされる
        private static void DeleteTemporaryFile(string temporaryPath)
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception)
            {
            }
        }

        private void Load()
        {
            if (!File.Exists(filePath))
            {
                return;
            }

            // 書き込み中の中断などで壊れたファイルがあっても、UI の起動は止めない
            try
            {
                var file = JsonUtility.FromJson<WindowStateFile>(File.ReadAllText(filePath));
                foreach (var state in file?.windows ?? new List<WindowState>())
                {
                    if (state?.key != null)
                    {
                        statesByKey[state.key] = state;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"UitkImgui: ウィンドウの状態を読めないため、既定の位置で始める ({filePath}): {exception.Message}");
                statesByKey.Clear();
            }
        }

        private void OnWindowChanged(UIWindow window, bool isVisibilityUndecided)
        {
            var bounds = window.Bounds;
            statesByKey[window.Key] = new WindowState
            {
                key = window.Key,
                x = bounds.x,
                y = bounds.y,
                width = bounds.width,
                height = bounds.height,
                isVisible = window.IsVisible.Value,
                isVisibilityUndecided = isVisibilityUndecided,
            };
            hasUnsavedChanges = true;
            isSaveScheduled = true;
            saveAtSeconds = Time.realtimeSinceStartupAsDouble + saveDelaySeconds;
        }
    }
}
