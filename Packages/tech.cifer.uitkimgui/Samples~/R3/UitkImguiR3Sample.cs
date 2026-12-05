using R3;
using UitkImgui;
using UitkImgui.R3;
using UnityEngine;

public sealed class UitkImguiR3Sample : MonoBehaviour
{
    private static readonly string[] Modes = { "OptionA", "OptionB", "OptionC" };

    private void Start()
    {
        var window = UI.AddGenre("R3").AddWindow("Controls");

        var title = new ReactiveProperty<string>("Exposure").AddTo(this);
        window.AddLabel(title);

        var exposure = window.AddSlider("Value", 0f, 100f, 50f);
        exposure.Value.AsObservable().Subscribe(value => Debug.Log($"Exposure: {value}")).AddTo(this);
        window.AddButton("Reset").OnClickAsObservable().Subscribe(_ => exposure.Value.Value = 50f).AddTo(this);

        // どちらに書いても、もう一方へ反映される
        var isAuto = window.AddToggle("Auto").Value.ToReactiveProperty().AddTo(this);
        isAuto.Subscribe(isOn => title.Value = isOn ? "Exposure (auto)" : "Exposure").AddTo(this);

        window.AddButtonRow(Modes).OnClickAsObservable().Subscribe(index => Debug.Log($"Clicked: {Modes[index]}")).AddTo(this);

        var transport = window.AddTransport(10f, 30f);
        transport.OnSeekAsObservable().Subscribe(time => Debug.Log($"Seek: {time}")).AddTo(this);
        Observable.EveryUpdate()
            .Where(_ => transport.IsPlaying.Value)
            .Subscribe(_ => AdvancePlayback(transport))
            .AddTo(this);
    }

    private void AdvancePlayback(TransportPart transport)
    {
        // 終端で止まったあとに再生を押したときは、先頭からやり直す
        var start = transport.Value.Value >= transport.Duration.Value ? 0f : transport.Value.Value;
        var time = start + Time.deltaTime * transport.Speed.Value;
        var isEnded = time >= transport.Duration.Value;
        transport.Value.Value = transport.IsLooping.Value ? Mathf.Repeat(time, transport.Duration.Value) : time;
        transport.IsPlaying.Value = !isEnded || transport.IsLooping.Value;
    }
}
