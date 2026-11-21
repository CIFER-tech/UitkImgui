# UitkImgui

UI Toolkit (ランタイム) で作る、IMGUI のように呼び出して並べる UI。
`AddButton` や `AddSlider` を呼ぶと、ウィンドウの中に上から順に並ぶ。値の変化は R3 で通知する。

```csharp
var window = UI.AddWindow("Camera", "Exposure"); // ジャンル名, ウィンドウ名

var title = new ReactiveProperty<string>("Exposure");
window.AddLabel(title);

var exposure = window.AddSlider("Value", 0f, 100f, 50f);
window.AddButton("Reset").OnClick
    .Subscribe(_ => exposure.Value.Value = 50f)
    .AddTo(this);
exposure.Value.Subscribe(value => Apply(value)).AddTo(this);

title.Value = "Exposure (auto)"; // 表示がすぐに変わる
```

## 必要なもの

- Unity 6 (6000.0) 以降
- Input System (`com.unity.inputsystem`)。Player Settings の `Active Input Handling` は `Input System Package (New)`。旧 Input Manager は使わない
- R3 (`com.cysharp.r3`、`org.nuget.r3`) と UniTask (`com.cysharp.unitask`)

依存は OpenUPM にある。使うプロジェクトの `Packages/manifest.json` に、次の `scopedRegistries` を足す。

```json
"scopedRegistries": [
  {
    "name": "OpenUPM",
    "url": "https://package.openupm.com",
    "scopes": ["com.cysharp"]
  },
  {
    "name": "Unity NuGet",
    "url": "https://unitynuget-registry.openupm.com",
    "scopes": ["org.nuget"]
  }
]
```

## UI の表示切り替え

Tab キーで、すべての UI を隠し、もう一度押すと戻す。キーは `InputAction` で、Input System の割り当てとして変えられる。

```csharp
UI.ToggleAction.ApplyBindingOverride("<Keyboard>/f1");       // キーを変える
UI.ToggleAction.AddBinding("<Gamepad>/select");               // ゲームパッドも足す
UI.IsVisible.Value = false;                                   // コードから隠す
UI.IsVisible.Subscribe(isVisible => Debug.Log(isVisible));    // 表示の変化を受ける
```

隠しても、窓の位置や値は保たれる。

## パーツ

すべてのパーツが `Label`、`Visible`、`Interactable` を持つ。値を持つパーツはさらに `Value` と `Current` を持つ。

| ジャンル | パーツ |
|---|---|
| 基本 | Button、Label、Toggle、Slider、IntSlider、Dropdown、TextField |
| マルチ・選択 | ButtonRow、SelectButtons、MultiSelectButtons、MultiToggle、Radio、MultiDropdown |
| 区切り・見出し | Separator、Header、Space、Foldout |
| 数値入力 | IntField、FloatField、Vector2、Vector3、Color、RangeSlider |
| 表示 | ProgressBar、Image、Log、AnimationCurve |

- `Value` は書き込みも購読もできる。Dropdown なら選んだ番号。
- `Current` はいま表示している文字列。読み取り専用。
- Add 系の引数は、固定値でも `ReactiveProperty` でも渡せる (`Bindable<T>`)。
- Dropdown の選択肢の名前は重複させない。UI Toolkit の `DropdownField` が、選択を文字列で扱うため。
- `AnimationClip` のカーブとキーは、ランタイムでは読めないため、パーツにしていない。
- `await button.OnClickAsync(token)` で、ボタンが押されるまで待てる。

## ウィンドウ

- 左端のジャンルタブから、ウィンドウの表示と非表示を切り替える。右上の x でも閉じる。
- タイトルバーのドラッグで移動、右下のつまみでサイズを変える。
- 位置・大きさ・表示状態は `Application.persistentDataPath/UitkImgui/windows.json` に保存し、次回起動時に戻す。パーツの値は保存しない。

## サンプル

Package Manager の UitkImgui で Samples の Basic を Import し、`Basic.unity` を開く。

## パーツを足す

`Runtime/Parts/<名前>/` に専用クラスと Add 系メソッド、`Runtime/Resources/UitkImgui/Parts/<名前>.uxml` に UXML を置く。スタイルは `UitkImgui.uss` に足す。

## フォント

日本語を表示するため、Noto Sans JP を同梱している。ライセンスは `Third Party Notices.md` を参照。
FontAsset などは `Tools > UitkImgui > Generate Resources` で作り直せる。
