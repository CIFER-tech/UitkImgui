using System.Linq;
using Cysharp.Threading.Tasks;
using R3;
using UitkImgui;
using UnityEngine;

public sealed class UitkImguiSample : MonoBehaviour
{
    private static readonly string[] Modes = { "OptionA", "OptionB", "OptionC" };

    // 項目が多く、名前も長いので、一覧にスクロールバーが出る
    private static readonly string[] Cameras =
    {
        "Live Gamer Ultra-Video 1920x1080 60fps", "Leap Motion Controller", "USB 2.0 Camera", "VTubeStudioCam",
        "CastCraft Screen", "WarudoCam", "WarudoCam #2", "WarudoCam #3", "WarudoCam #4", "OBS Virtual Camera",
        "Streaming Center Virtual Camera Device",
    };

    private void Start()
    {
        BuildStatusBar();
        BuildControlsWindow();
        BuildSelectWindow();
        BuildNumberWindow();
        BuildDisplayWindow();
        BuildTransportWindow();
        BuildInteractableWindow();
    }

    private void BuildStatusBar()
    {
        // 時刻、稼働時間、FPS は組み込み。要らないものは Visible で消せる
        var statusBar = UI.StatusBar;
        var button = statusBar.AddButton("Button");
        button.OnClick
            .Subscribe(_ => Debug.Log("Status bar button clicked"))
            .AddTo(this);
        var toggle = statusBar.AddToggle("Toggle");
        var multiDropdown = statusBar.AddMultiDropdown("Multi Dropdown", Modes);
        var transport = statusBar.AddTransport(10f, 30f);
        DrivePlayback(transport);

        var frameLabel = statusBar.AddLabel("Sample 0");
        var frameProgress = statusBar.AddProgressBar(string.Empty, 0f, 100f);
        Observable.EveryUpdate()
            .Subscribe(_ =>
            {
                // 隠れているあいだは、毎フレームの文字列を作らない
                if (frameLabel.Visible.Value)
                {
                    frameLabel.Label.Value = $"Sample {Time.frameCount}";
                }
                frameProgress.Value.Value = Time.frameCount % 100;
            })
            .AddTo(this);

        var buttonRow = statusBar.AddButtonRow(Modes);
        var selectButtons = statusBar.AddSelectButtons("Single", Modes);
        var multiSelectButtons = statusBar.AddMultiSelectButtons("Multi", Modes);
        var multiToggle = statusBar.AddMultiToggle("Toggles", Modes);
        var radio = statusBar.AddRadio("Radio", Modes);
        var dropdown = statusBar.AddDropdown("Dropdown", Modes);
        var textField = statusBar.AddTextField("Text", "Camera");
        var intField = statusBar.AddIntField("Int", 1);
        var floatField = statusBar.AddFloatField("Float", 1.5f);
        var slider = statusBar.AddSlider("Slider", 0f, 100f, 40f);
        var intSlider = statusBar.AddIntSlider("Int Slider", 0, 10, 3);
        var rangeSlider = statusBar.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f));
        var intRangeSlider = statusBar.AddIntRangeSlider("Int Range", 0, 10, new Vector2Int(2, 8));
        var vector2 = statusBar.AddVector2("Vector2", new Vector2(1f, 2f));
        var vector3 = statusBar.AddVector3("Vector3", new Vector3(1f, 2f, 3f));
        var vector4 = statusBar.AddVector4("Vector4", new Vector4(1f, 2f, 3f, 4f));
        var color = statusBar.AddColor("Color", Color.cyan);
        var curve = statusBar.AddAnimationCurve("Curve", AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
        var image = statusBar.AddImage("Image", Texture2D.whiteTexture);
        var separator = statusBar.AddSeparator();
        var header = statusBar.AddHeader("Header");
        var space = statusBar.AddSpace();
        var foldout = statusBar.AddFoldout("Foldout", isExpanded: false);
        foldout.AddLabel("Inside");
        var log = statusBar.AddLog(10);
        log.Add("log");
        var startStop = statusBar.AddStartStopButton();
        startStop.OnClick.Subscribe(_ => startStop.IsActive.Value = !startStop.IsActive.Value).AddTo(this);

        BuildStatusBarSelector(new (string Name, UIPart Part)[]
        {
            ("Button", button),
            ("Toggle", toggle),
            ("Multi Dropdown", multiDropdown),
            ("Transport", transport),
            ("Frame Count", frameLabel),
            ("Frame Progress", frameProgress),
            ("Button Row", buttonRow),
            ("Select Buttons", selectButtons),
            ("Multi Select Buttons", multiSelectButtons),
            ("Multi Toggle", multiToggle),
            ("Radio", radio),
            ("Dropdown", dropdown),
            ("Text Field", textField),
            ("Int Field", intField),
            ("Float Field", floatField),
            ("Slider", slider),
            ("Int Slider", intSlider),
            ("Range Slider", rangeSlider),
            ("Int Range Slider", intRangeSlider),
            ("Vector2", vector2),
            ("Vector3", vector3),
            ("Vector4", vector4),
            ("Color", color),
            ("Animation Curve", curve),
            ("Image", image),
            ("Separator", separator),
            ("Header", header),
            ("Space", space),
            ("Foldout", foldout),
            ("Log", log),
            ("Start Stop Button", startStop),
        });
    }

    // 全部を出すと帯に入りきらないので、窓で選んだパーツだけを帯に出す。隠すだけなので、並び順と値は保たれる
    private void BuildStatusBarSelector((string Name, UIPart Part)[] entries)
    {
        var window = UI.AddWindow("Basic", "Header Parts");
        var selector = window.AddMultiDropdown("Parts", entries.Select(entry => entry.Name).ToArray());
        selector.Value
            .Subscribe(selected =>
            {
                for (var i = 0; i < entries.Length; i++)
                {
                    entries[i].Part.Visible.Value = selected.Contains(i);
                }
            })
            .AddTo(this);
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

        var recording = window.AddStartStopButton();
        recording.OnClick.Subscribe(_ => recording.IsActive.Value = !recording.IsActive.Value).AddTo(this);

        window.AddToggle("Auto").Value
            .Subscribe(isOn => title.Value = isOn ? "Exposure (auto)" : "Exposure")
            .AddTo(this);
        window.AddIntSlider("Count", 0, 10, 3);
        window.AddDropdown("Mode", Modes);
        window.AddDropdown("Camera", Cameras);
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

        var interactable = window.AddToggle("Interactable", false);
        window.AddSeparator();

        var foldout = window.AddFoldout("Foldout", isExpanded: true);
        foldout.AddTextField("Text", "Inside");

        var parts = new UIPart[]
        {
            window.AddButton("Button"),
            window.AddButtonRow(Modes),
            window.AddSelectButtons("Single", Modes),
            window.AddMultiSelectButtons("Multi", Modes),
            window.AddMultiToggle("Toggles", Modes),
            window.AddRadio("Radio", Modes),
            window.AddDropdown("Dropdown", Modes),
            window.AddMultiDropdown("Multi Dropdown", Modes),
            window.AddToggle("Toggle"),
            window.AddTextField("Text", "Camera"),
            window.AddIntField("Int", 1),
            window.AddFloatField("Float", 1.5f),
            window.AddSlider("Slider", 0f, 100f, 40f),
            window.AddIntSlider("Int Slider", 0, 10, 3),
            window.AddRangeSlider("Range", 0f, 10f, new Vector2(2f, 8f)),
            window.AddIntRangeSlider("Int Range", 0, 10, new Vector2Int(2, 8)),
            window.AddVector2("Vector2", new Vector2(1f, 2f)),
            window.AddVector3("Vector3", new Vector3(1f, 2f, 3f)),
            window.AddVector4("Vector4", new Vector4(1f, 2f, 3f, 4f)),
            window.AddColor("Color", Color.cyan),
            window.AddAnimationCurve("Curve", AnimationCurve.EaseInOut(0f, 0f, 1f, 1f)),
            window.AddProgressBar("Progress", 0f, 1f),
            window.AddImage("Image", Texture2D.whiteTexture),
            window.AddLog(10),
            window.AddStartStopButton(),
            foldout,
        };

        interactable.Value.Subscribe(isInteractable =>
        {
            foreach (var part in parts)
            {
                part.Interactable.Value = isInteractable;
            }
        }).AddTo(this);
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

    private void BuildTransportWindow()
    {
        var window = UI.AddWindow("Value", "Transport");

        DrivePlayback(window.AddTransport(10f, 30f));
    }

    // 時刻を進めるのは利用側。Timeline なら、ここで director.time を Value へ写し、OnSeek で director.time へ戻す
    private void DrivePlayback(TransportPart transport)
    {
        Observable.EveryUpdate()
            .Where(_ => transport.IsPlaying.Value)
            .Subscribe(_ =>
            {
                // 終端で止まったあとに再生を押したときは、先頭からやり直す
                var start = transport.Value.Value >= transport.Duration.Value ? 0f : transport.Value.Value;
                var time = start + Time.deltaTime * transport.Speed.Value;
                var isEnded = time >= transport.Duration.Value;
                transport.Value.Value = transport.IsLooping.Value ? Mathf.Repeat(time, transport.Duration.Value) : time;
                transport.IsPlaying.Value = !isEnded || transport.IsLooping.Value;
            })
            .AddTo(this);
    }

    private async UniTaskVoid WaitForClickAsync(ButtonPart button)
    {
        await button.OnClickAsync(destroyCancellationToken);
        Debug.Log("Clicked once");
    }
}
