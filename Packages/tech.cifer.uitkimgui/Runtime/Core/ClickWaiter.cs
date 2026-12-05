using System;
using System.Threading;
using System.Threading.Tasks;

namespace UitkImgui
{
    // 次に押されるまでを待つ。押される前に、パーツが破棄されるか、cancellationToken が取り消されたら、キャンセルにする
    internal sealed class ClickWaiter<TResult> : IDisposable
    {
        private readonly TaskCompletionSource<TResult> completion = new();
        private DisposableBag owner;
        private Action detach;
        private CancellationTokenRegistration cancellationRegistration;
        private CancellationToken cancellationToken;
        private bool isFinished;

        internal Task<TResult> Start(DisposableBag owner, Action detach, CancellationToken cancellationToken)
        {
            this.owner = owner;
            this.detach = detach;
            this.cancellationToken = cancellationToken;
            owner.Add(this);
            if (!isFinished)
            {
                // 別のスレッドから取り消されても、メインスレッドで終わらせる。
                // Register の useSynchronizationContext は、取り消し元がメインスレッドを待つので、
                // Finish の cancellationRegistration.Dispose() とデッドロックする
                var mainContext = SynchronizationContext.Current;
                var mainThreadId = Environment.CurrentManagedThreadId;
                cancellationRegistration = cancellationToken.Register(() =>
                {
                    if (Environment.CurrentManagedThreadId == mainThreadId)
                    {
                        Dispose();
                    }
                    else
                    {
                        mainContext.Post(_ => Dispose(), null);
                    }
                });
            }
            return completion.Task;
        }

        internal void Complete(TResult result)
        {
            // 別のスレッドからの取り消しは Post で届くので、その前に押されることがある
            if (cancellationToken.IsCancellationRequested)
            {
                Dispose();
                return;
            }
            if (Finish())
            {
                completion.SetResult(result);
            }
        }

        public void Dispose()
        {
            if (!Finish())
            {
                return;
            }
            if (cancellationToken.IsCancellationRequested)
            {
                completion.TrySetCanceled(cancellationToken);
            }
            else
            {
                completion.SetCanceled();
            }
        }

        private bool Finish()
        {
            if (isFinished)
            {
                return false;
            }
            isFinished = true;
            detach();
            cancellationRegistration.Dispose();
            owner.Remove(this);
            return true;
        }
    }
}
