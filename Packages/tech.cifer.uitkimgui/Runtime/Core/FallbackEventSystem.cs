#if !UNITY_2023_2_OR_NEWER && UITKIMGUI_UGUI
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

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
        // ownModule.actionsAsset は利用側が差し替えられるので、割り当てた既定のアクションは別に覚える
        private InputActionAsset assignedDefaultActions;
        private int checkedEventSystemCount;
        // 無効な EventSystem は数に入らず、それが消えても数は変わらないので、代わりを作らない理由になっている間は見張る
        private EventSystem disabledUserEventSystem;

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
            // 利用側のモジュールが現れて次の Update までに消えると、数は変わらないまま、共有している既定のアクションが破棄される。
            // 利用側がアセットを外した場合と区別するため、割り当てたアセットを参照したままかも見る
            var isOwnDefaultActionsDisposed = ownModule != null && ownModule.enabled
                && ReferenceEquals(ownModule.actionsAsset, assignedDefaultActions) && assignedDefaultActions == null;
            if (isOwnDefaultActionsDisposed)
            {
                // 割り当て直すだけではアクションが有効にならないので、入れ直す。
                // Input System 1.14.1 以降は、入れ直すだけでは、破棄されたアクションを割り当て直さない
                ownModule.enabled = false;
                ownModule.AssignDefaultActions();
                assignedDefaultActions = ownModule.actionsAsset;
                ownModule.enabled = true;
            }
            var isDisabledOneGone = !ReferenceEquals(disabledUserEventSystem, null)
                && (disabledUserEventSystem == null || !disabledUserEventSystem.gameObject.activeInHierarchy);
            // 利用側の EventSystem が足されるのと同時に自分のものが破棄されると、数は変わらない
            if (EnabledEventSystems.Count == checkedEventSystemCount && !isDisabledOneGone && !IsOwnEventSystemDestroyed())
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
            if (IsOwnEventSystemDestroyed())
            {
                eventSystemObject = null;
                ReassignDisposedDefaultActions();
            }

            EventSystem otherEventSystem = null;
            foreach (var eventSystem in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            {
                if (eventSystem.gameObject != eventSystemObject)
                {
                    otherEventSystem = eventSystem;
                }
            }
            disabledUserEventSystem = EnabledEventSystems.Count == 0 ? otherEventSystem : null;

            if (otherEventSystem != null)
            {
                if (eventSystemObject != null)
                {
                    RemoveOwnEventSystem();
                }
                RestorePanelRaycaster();
                return;
            }
            if (eventSystemObject != null)
            {
                return;
            }
            DestroyInactivePanelRaycasters();
            eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(transform);
            eventSystemObject.AddComponent<EventSystem>();
            ownModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            ownModule.AssignDefaultActions();
            assignedDefaultActions = ownModule.actionsAsset;
        }

        private void RemoveOwnEventSystem()
        {
            // Destroy はフレームの終わりまで効かない。同じフレームの次の確認で利用側のものと数えず、下の入れ直しがパネル用の GameObject を作れるよう、すぐに破棄する
            DestroyImmediate(eventSystemObject);
            eventSystemObject = null;
            ReassignDisposedDefaultActions();
        }

        // 重複した EventSystem を消すスクリプトなど、ほかが破棄することがある
        private bool IsOwnEventSystemDestroyed()
        {
            return !ReferenceEquals(eventSystemObject, null) && eventSystemObject == null;
        }

        private void ReassignDisposedDefaultActions()
        {
            // 既定のアクションはすべてのモジュールが共有していて、1 つを無効にすると破棄されるので、使っていた利用側のモジュールに割り当て直させる。
            // 1 つずつ入れ直すと、次の無効化が、割り当て直したアクションを破棄するので、すべて無効にしてから有効にする
            var brokenModules = new List<InputSystemUIInputModule>();
            foreach (var module in FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None))
            {
                if (module.enabled && ReferenceEquals(module.actionsAsset, assignedDefaultActions))
                {
                    module.enabled = false;
                    brokenModules.Add(module);
                }
            }
            foreach (var module in brokenModules)
            {
                // Input System 1.14.1 以降は、無効にしても割り当てが残り、有効にするだけでは割り当て直さない
                module.AssignDefaultActions();
                module.enabled = true;
            }
        }

        // UI Toolkit のパネル用の GameObject (PanelRaycaster) は、持ち主の EventSystem と一緒に消えるか、非アクティブになる。
        // ほかの EventSystem は有効になるときにしか作らないので、入れ直して作らせる
        private static void RestorePanelRaycaster()
        {
            foreach (var raycaster in FindObjectsByType<PanelRaycaster>(FindObjectsSortMode.None))
            {
                if (IsPanelObject(raycaster))
                {
                    return;
                }
            }
            DestroyInactivePanelRaycasters();
            var current = EventSystem.current;
            if (current != null)
            {
                current.enabled = false;
                current.enabled = true;
            }
        }

        // 非アクティブになった EventSystem の下にパネル用の GameObject が残っていると、新しく作られない
        private static void DestroyInactivePanelRaycasters()
        {
            foreach (var raycaster in FindObjectsByType<PanelRaycaster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!raycaster.gameObject.activeInHierarchy && IsPanelObject(raycaster))
                {
                    DestroyImmediate(raycaster.gameObject);
                }
            }
        }

        // 利用側が自分で置いた PanelRaycaster と区別するため、uGUI が作る形 (EventSystem の子) かを見る
        private static bool IsPanelObject(PanelRaycaster raycaster)
        {
            var parent = raycaster.transform.parent;
            return parent != null && parent.GetComponent<EventSystem>() != null;
        }
    }
}
#endif
