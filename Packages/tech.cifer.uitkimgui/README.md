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

- Unity 2022.3 以降
- Input System (`com.unity.inputsystem`)。Player Settings の `Active Input Handling` は `Input System Package (New)`。旧 Input Manager は使わない
- R3 (`com.cysharp.r3`、`org.nuget.r3`) と UniTask (`com.cysharp.unitask`)

Unity 2023.2 より前の UI Toolkit が Input System の入力を受けるには、`EventSystem` と `InputSystemUIInputModule` が必要になる。シーンに `EventSystem` がないときは UitkImgui が作り、利用側の `EventSystem` があるときはそれを使う。実行中に利用側の `EventSystem` を足したときは、次の `Update` で切り替わるので、`EventSystem.current` を使う操作はそのあとに行う。利用側の `EventSystem` コンポーネントを `enabled = false` にしたときは、入力を止める意図とみなして代わりを作らないので、UitkImgui の UI も操作できない。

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

Tab キーで、すべての UI を隠し、もう一度押すと戻す。

```csharp
UI.ToggleAction.ApplyBindingOverride("<Keyboard>/f1");       // 実行中だけキーを変える
UI.IsVisible.Value = false;                                   // コードから隠す
UI.IsVisible.Subscribe(isVisible => Debug.Log(isVisible));    // 表示の変化を受ける
```

隠しても、窓の位置や値は保たれる。

## 入力の割り当て

UitkImgui のキーとマウスの操作は、Input System の project-wide actions (`Project Settings > Input System Package`) の `UitkImgui` map から読む。割り当ての変更やゲームパッドの追加は、そこで行う。

| アクション | 操作 | 既定の割り当て |
|---|---|---|
| `ToggleVisibility` | UI の表示切り替え | Tab |
| `CurveZoom` | AnimationCurve の編集パネルの拡大縮小 | マウスのホイール |
| `CurvePan` | AnimationCurve の編集パネルの移動 | マウスの中ボタン |

Editor は足りないアクションを自動で足し、割り当てが 1 つもないアクションには既定の割り当てを足す。project-wide actions が未設定のプロジェクトでは、`Assets/InputSystem_Actions.inputactions` を作って設定する。その名前に `UitkImgui` map のない別のアセットがあるときは、番号を付けた名前で作る。この自動の処理は `Project Settings > UitkImgui` で止められる。この設定は `ProjectSettings/` に保存されるので、チームで共有できる。

`UI.ToggleAction`、`UI.CurveZoomAction`、`UI.CurvePanAction` は、アクションがないと `null` を返す。

## パーツ

すべてのパーツが `Label`、`Visible`、`Interactable` を持つ。値を持つパーツはさらに `Value` と `Current` を持つ。

| ジャンル | パーツ |
|---|---|
| 基本 | Button、Label、Toggle、Slider、IntSlider、Dropdown、TextField |
| マルチ・選択 | ButtonRow、SelectButtons、MultiSelectButtons、MultiToggle、Radio、MultiDropdown |
| 区切り・見出し | Separator、Header、Space、Foldout |
| 数値入力 | IntField、FloatField、Vector2、Vector3、Vector4、Color、RangeSlider、AnimationCurve |
| 表示 | ProgressBar、Image、Log |
| 再生 | Transport |

- `Value` は書き込みも購読もできる。Dropdown なら選んだ番号。
- `Current` はいま表示している文字列。読み取り専用。
- Add 系の引数は、固定値でも `ReactiveProperty` でも渡せる (`Bindable<T>`)。
- Vector2、Vector3、Vector4 は、軸のラベル (X、Y、Z、W) を、`AddVector3(label, value, "Width", "Height", "Depth")` のように渡して変えられる。`AxisLabels` で、後からも変えられる。
- Dropdown の選択肢の名前は重複させない。UI Toolkit の `DropdownField` が、選択を文字列で扱うため。
- `AnimationClip` のカーブとキーは、ランタイムでは読めないため、パーツにしていない。
- AnimationCurve は、プレビューを押すと編集パネルが開く (キーが 2 つ未満のカーブは、開かない)。キーはドラッグで動かし、空いた所のダブルクリックで足し、キーのダブルクリックで消す。選んだキーのタンジェントは、ハンドルで動かす (左右は連動し、Alt を押している間は片側だけ)。編集のたびに、複製した `AnimationCurve` が `Value` に入る。表示範囲は、パネルを開いたときだけカーブに合わせる。キーは、いま表示している範囲の外へはドラッグで動かせないので、外へ動かすときは、先に縮小するか、time と value の欄に入力する。そのあとは、ホイールで拡大縮小、中クリックのドラッグで移動する (割り当ては「入力の割り当て」を参照)。
- `await button.OnClickAsync(token)` で、ボタンが押されるまで待てる。
- Transport は、先頭へ戻る・コマ送り・再生と一時停止・シークバ・タイムコード (`hh:mm:ss:ff`)・速度・ループを 1 つにしたパーツ。`Value` が現在時刻 (秒)。時刻を進めるのは利用側で、部品は進めない。`Speed` と `IsLooping` も、部品は値を持つだけで、速度やループを適用するのは利用側。UI の操作で時刻が変わったときだけ `OnSeek` が出るので、毎フレーム `Value` へ書き込んでも、自分の書き込みと区別できる。コマ送りの 1 フレームは `1 / FrameRate` 秒。

```csharp
var transport = window.AddTransport((float)director.duration, 30f);
transport.OnSeek.Subscribe(time => { director.time = time; director.Evaluate(); }).AddTo(this);
transport.IsPlaying.Skip(1).Subscribe(isPlaying =>
{
    if (isPlaying)
    {
        director.Play();
    }
    else
    {
        director.Pause();
    }
}).AddTo(this);
Observable.EveryUpdate().Subscribe(_ => transport.Value.Value = (float)director.time).AddTo(this);
```

## 画面の枠 (L 字の帯)

画面の左と上に、帯を置く。

- 左の帯にジャンルのボタンが縦に並ぶ。押すと、そのジャンルの窓名の一覧が、帯の右へ出る (上詰め)。選ばれているジャンルをもう一度押すと、一覧を閉じる。
- 上の帯に、現在時刻、アプリを起動してからの時間、FPS が出る。FPS は 0.5 秒ごとの平均。

上の帯には、窓と同じ Add 系で要素を足せる。足した要素は、組み込みの要素の右へ並ぶ。

```csharp
UI.StatusBar.AddLabel(playerName);
UI.StatusBar.AddButton("Pause").OnClick.Subscribe(_ => Pause()).AddTo(this);
UI.StatusBar.Fps.Visible.Value = false; // 組み込みの要素は、Visible で消せる (Clock、Uptime、Fps)
```

帯では、どのパーツも 1 行の高さで横に並ぶ。Image と AnimationCurve は小さなプレビュー、Log は最新の 1 行になる。AnimationCurve のプレビューを押すと、編集パネルが開く。帯の幅に収まらない分は、右が切れる。

## 数値のドラッグ

数値の欄 (IntField、FloatField、Vector2・3・4 の各軸、Color の RGBA、RangeSlider の下限と上限) は、左右へドラッグして増減できる。

- 左ボタンのドラッグ: 通常の量。値が大きいほど、1px あたりの変化が大きい。
- 右ボタンのドラッグ: その 1/10 の量。
- 動かさずに離したときは、クリックして文字を入力できる。

## ウィンドウ

- 左の帯のジャンルから出る窓名のボタンで、ウィンドウの表示と非表示を切り替える。右上の x でも閉じる。
- タイトルバーのドラッグで移動、右下のつまみでサイズを変える。
- 位置・大きさ・表示状態は `Application.persistentDataPath/UitkImgui/windows.json` に保存し、次回起動時に戻す。パーツの値は保存しない。

## 同じパネルにほかの UI がある場合

ドロップダウンの一覧は、窓の外 (パネルの直下) に出るため、そのスタイルはパネル全体に掛かる。ホストのアプリのドロップダウンも、同じ見た目になる。
ほかの UI と見た目を分けたいときは、UitkImgui だけの `PanelSettings` を使う (既定のまま)。

## サンプル

Package Manager の UitkImgui で Samples の Basic を Import し、`Basic.unity` を開く。

## Unity 2022.3 での確認

開発用プロジェクトは Unity 6 を使う。Unity 2022.3 のテストは、このリポジトリのスクリプトで実行する。スクリプトは一時プロジェクトを `%TEMP%\UitkImgui-Unity2022` に作り、EditMode と PlayMode のテストを流す。

```powershell
.\tools\Test-Unity2022.ps1                              # 既定は 2022.3.62f3
.\tools\Test-Unity2022.ps1 -EditorVersion 2022.3.40f1
```

## パーツを足す

`Runtime/Parts/<名前>/` に専用クラスと Add 系メソッド、`Runtime/Resources/UitkImgui/Parts/<名前>.uxml` に UXML を置く。スタイルは、窓の構造とパーツの形なら `UitkImgui.Window.uss`、既定のテーマの塗り直しなら `UitkImgui.Controls.uss`、上部バーで 1 行に収める規則なら `UitkImgui.StatusBar.uss` に足す。色と大きさの変数は `UitkImgui.Tokens.uss` にある。
パーツの塗り直しは、`uitkimgui-surface` クラスを持つ要素 (窓、上部バー) の中に掛かる。パーツから窓の直下などへ移して重ねる要素を作るときは、その要素にも `uitkimgui-surface` を付ける。
ドキュメントの外に出るもの (ドロップダウンの一覧) のスタイルは、`UitkImgui.Popup.uss` と `UitkImgui.Scroller.uss` に足す。

## フォント

日本語を表示するため、Noto Sans JP (Medium) を同梱している。ライセンスは `Third Party Notices.md` を参照。
FontAsset などは `Tools > UitkImgui > Generate Resources` で作り直せる。
