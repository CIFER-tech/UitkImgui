#if !UNITY_2023_2_OR_NEWER
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace UitkImgui
{
    // 2023.2 より前の UI Toolkit は、Input System の入力を、EventSystem と InputSystemUIInputModule を通して受ける
    internal sealed class FallbackEventSystem : MonoBehaviour
    {
        // 利用側があとから足す EventSystem は、通知がなく、uGUI は数も公開していない。毎フレーム、確保せずに数えるために、内部の一覧を読む
        private static readonly IList EnabledEventSystems =
            (IList)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

        private GameObject eventSystemObject;
        private InputSystemUIInputModule ownModule;
        private int checkedEventSystemCount;

        private void Awake()
        {
            CreateOrRemove();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void Update()
        {
            // 利用側のモジュールが現れて次の Update までに消えると、数は変わらないまま、共有している既定のアクションが破棄される
            if (eventSystemObject != null && ownModule.actionsAsset == null)
            {
                // 割り当て直すだけではアクションが有効にならないので、入れ直す
                ownModule.enabled = false;
                ownModule.enabled = true;
            }
            if (EnabledEventSystems.Count == checkedEventSystemCount)
            {
                return;
            }
            checkedEventSystemCount = EnabledEventSystems.Count;
            CreateOrRemove();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            CreateOrRemove();
        }

        // Single の読み込みでは、新しいシーンの EventSystem が現れる前に呼ばれるので、すぐには作らず、次の Update で確認する
        private void OnSceneUnloaded(Scene scene)
        {
            checkedEventSystemCount = -1;
        }

        // 利用側の EventSystem があるあいだは、2 つにならないよう、自分のものをなくす
        private void CreateOrRemove()
        {
            var hasOtherEventSystem = false;
            foreach (var eventSystem in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            {
                hasOtherEventSystem |= eventSystem.gameObject != eventSystemObject;
            }

            if (hasOtherEventSystem)
            {
                if (eventSystemObject != null)
                {
                    RemoveOwnEventSystem();
                }
                return;
            }
            if (eventSystemObject != null)
            {
                return;
            }
            eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(transform);
            eventSystemObject.AddComponent<EventSystem>();
            ownModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            ownModule.AssignDefaultActions();
        }

        private void RemoveOwnEventSystem()
        {
            var defaultActions = ownModule.actionsAsset;
            // Destroy はフレームの終わりまで効かないので、同じフレームの次の確認で、利用側のものと数えないようにする
            eventSystemObject.SetActive(false);
            Destroy(eventSystemObject);
            eventSystemObject = null;

            // 既定のアクションはすべてのモジュールが共有していて、1 つを無効にすると破棄されるので、使っていた利用側のモジュールに割り当て直させる。
            // 1 つずつ入れ直すと、次の無効化が、割り当て直したアクションを破棄するので、すべて無効にしてから有効にする
            var brokenModules = new List<InputSystemUIInputModule>();
            foreach (var module in FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None))
            {
                if (module.enabled && ReferenceEquals(module.actionsAsset, defaultActions))
                {
                    module.enabled = false;
                    brokenModules.Add(module);
                }
            }
            foreach (var module in brokenModules)
            {
                module.enabled = true;
            }
        }
    }
}
#endif
