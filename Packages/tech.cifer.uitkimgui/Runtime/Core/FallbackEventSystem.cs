#if !UNITY_2023_2_OR_NEWER
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace UitkImgui
{
    // 2023.2 より前の UI Toolkit は、Input System の入力を、EventSystem と InputSystemUIInputModule を通して受ける
    internal sealed class FallbackEventSystem : MonoBehaviour
    {
        private GameObject eventSystemObject;

        private void Awake()
        {
            CreateOrRemove();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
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

        private void OnSceneUnloaded(Scene scene)
        {
            CreateOrRemove();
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
                    // Destroy はフレームの終わりまで効かないので、同じフレームの次の確認で、利用側のものと数えないようにする
                    eventSystemObject.SetActive(false);
                    Destroy(eventSystemObject);
                    eventSystemObject = null;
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
            eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
#endif
