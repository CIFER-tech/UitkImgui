using Cysharp.Threading.Tasks;
using R3;
using UitkImgui;
using UnityEngine;

public sealed class UitkImguiSample : MonoBehaviour
{
    private static readonly string[] Modes = { "OptionA", "OptionB", "OptionC" };

    private void Start()
    {
        BuildStatusBar();
        BuildControlsWindow();
        BuildSelectWindow();
        BuildNumberWindow();
        BuildDisplayWindow();
        BuildInteractableWindow();
    }

    private void BuildStatusBar()
    {
        // 時刻、稼働時間、FPS は組み込み。要らないものは Visible で消せる
        UI.StatusBar.AddLabel("Sample");
    }

    private void BuildControlsWindow()
    {
        var window = UI.AddWindow("Basic", "Controls");

        var title = new ReactiveProperty<string>("Exposure");
        window.AddLabel(title);

        var exposure = window.AddSlider("Value", 0f, 100f, 50f);
        exposure.Value.Subscribe(value => Debug.Log($"Exposure: {value}")).AddTo(this);

        var reset = window.AddButton("Reset");
        reset.OnClick.Subscribe(_ => exposure.Value.Value = 50f).AddTo(this);

        window.AddToggle("Auto").Value
            .Subscribe(isOn => title.Value = isOn ? "Exposure (auto)" : "Exposure")
            .AddTo(this);
        window.AddIntSlider("Count", 0, 10, 3);
        window.AddDropdown("Mode", Modes);
        window.AddTextField("Name", "Camera");

        var wait = window.AddButton("Wait for click");
        WaitForClickAsync(wait).Forget();
    }

    private void BuildSelectWindow()
    {
        var window = UI.AddWindow("Basic", "Select");

        var buttonRow = window.AddButtonRow(Modes);
        buttonRow.OnClick.Subscribe(index => Debug.Log($"Clicked: {Modes[index]}")).AddTo(this);

        window.AddSelectButtons("Single", Modes);
        window.AddMultiSelectButtons("Multi", Modes);
        window.AddMultiToggle("Toggles", Modes);
        window.AddRadio("Radio", Modes);
        window.AddRadio("Radio (row)", Modes, isHorizontal: true);
        window.AddMultiDropdown("Dropdown", Modes);
    }

    private void BuildNumberWindow()
    {
        var window = UI.AddWindow("Value", "Numbers");

        window.AddHeader("Fields");
        window.AddIntField("Int", 1);
        window.AddFloatField("Float", 1.5f);
        window.AddVector2("Size", new Vector2(1f, 2f), "W", "H");
        window.AddVector3("Vector3", new Vector3(1f, 2f, 3f));
        window.AddVector4("Vector4", new Vector4(1f, 2f, 3f, 4f));
        window.AddColor("Color", Color.cyan);
        window.AddSeparator();

        var foldout = window.AddFoldout("Range", isExpanded: false);
        foldout.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));
        foldout.AddIntRangeSlider("Int Range", 0, 10, new Vector2Int(2, 8));
        window.AddSpace();
    }

    private void BuildInteractableWindow()
    {
        var window = UI.AddWindow("Basic", "Interactable");

        window.AddHeader("Interactable = false");
        window.AddTextField("Name", "Camera").Interactable.Value = false;
        window.AddFloatField("Float", 1.5f).Interactable.Value = false;
        window.AddSlider("Value", 0f, 100f, 40f).Interactable.Value = false;
        window.AddToggle("Auto").Interactable.Value = false;
        window.AddDropdown("Mode", Modes).Interactable.Value = false;
        window.AddButton("Reset").Interactable.Value = false;

        window.AddSeparator();
        window.AddHeader("Interactable = true");
        window.AddTextField("Name", "Camera");
        window.AddSlider("Value", 0f, 100f, 40f);
    }

    private void BuildDisplayWindow()
    {
        var window = UI.AddWindow("Value", "Display");

        var progress = window.AddProgressBar("Progress", 0f, 1f);
        window.AddAnimationCurve("Curve", AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
        var log = window.AddLog(50);
        window.AddImage("Image", Texture2D.whiteTexture);

        Observable.Interval(System.TimeSpan.FromSeconds(1))
            .Subscribe(_ =>
            {
                progress.Value.Value = Mathf.Repeat(progress.Value.Value + 0.1f, 1f);
                log.Add($"progress {progress.Current.CurrentValue}");
            })
            .AddTo(this);
    }

    private async UniTaskVoid WaitForClickAsync(ButtonPart button)
    {
        await button.OnClickAsync(destroyCancellationToken);
        Debug.Log("Clicked once");
    }
}
