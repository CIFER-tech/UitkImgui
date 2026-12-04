using System;
using UnityEngine;

namespace UitkImgui
{
    internal static class EventListenersExtensions
    {
        internal static void Raise(this EventListeners<Action> listeners)
        {
            foreach (Action listener in listeners.List)
            {
                try
                {
                    listener();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        internal static void Raise<T>(this EventListeners<Action<T>> listeners, T argument)
        {
            foreach (Action<T> listener in listeners.List)
            {
                try
                {
                    listener(argument);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
