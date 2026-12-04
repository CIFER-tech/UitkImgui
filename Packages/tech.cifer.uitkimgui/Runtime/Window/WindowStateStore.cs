using System;
using System.Collections.Generic;
using System.IO;
using R3;
using UnityEngine;

namespace UitkImgui
{
    internal sealed class WindowStateStore : IDisposable
    {
        private readonly string filePath;
        private readonly Dictionary<string, WindowState> statesByKey = new();
        private readonly Subject<Unit> changedSubject = new();
        private readonly CompositeDisposable disposables = new();
        private bool hasUnsavedChanges;

        internal WindowStateStore(string filePath, TimeSpan saveDelay)
        {
            this.filePath = filePath;
            Load();
            // 操作のたびに書かず、止まってから 1 回だけ書く。
            // 一時停止のメニューなどで timeScale が 0 でも保存が進むよう、実時間で数える
            changedSubject.Debounce(saveDelay, UnityTimeProvider.UpdateIgnoreTimeScale).Subscribe(_ => Save()).AddTo(disposables);
        }

        internal void Attach(UIWindow window)
        {
            if (statesByKey.TryGetValue(window.Key, out var state))
            {
                window.SetBounds(new Rect(state.x, state.y, state.width, state.height));
                window.IsVisible.Value = state.isVisible;
            }

            // store より先に破棄される窓を購読が参照し続けないよう、窓ごとにまとめて外す
            var subscriptions = new CompositeDisposable();
            window.BoundsChanged.Subscribe(_ => OnWindowChanged(window)).AddTo(subscriptions);
            window.IsVisible.Skip(1).Subscribe(_ => OnWindowChanged(window)).AddTo(subscriptions);
            disposables.Add(subscriptions);
            window.Disposed += _ => disposables.Remove(subscriptions);
        }

        public void Dispose()
        {
            disposables.Dispose();
            changedSubject.Dispose();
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

        private void OnWindowChanged(UIWindow window)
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
            };
            hasUnsavedChanges = true;
            changedSubject.OnNext(Unit.Default);
        }
    }
}
