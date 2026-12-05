# UitkImgui

UI Toolkit (ランタイム) で作る、IMGUI のように呼び出して並べる UI。
`AddButton` や `AddSlider` を呼ぶと、ウィンドウの中に上から順に並ぶ。値の変化は `UiValue<T>` と C# の `event` で通知する。

```csharp
var camera = UI.AddGenre("Camera");           // 左の帯のジャンル
var window = camera.AddWindow("Exposure");    // ジャンルの中のウィンドウ

var title = new UiValue<string>("Exposure");
window.AddLabel(title);

var exposure = window.AddSlider("Value", 0f, 100f, 50f);
window.AddButton("Reset").Clicked += () => exposure.Value.Value = 50f;
exposure.Value.Subscribe(value => Apply(value)).AddTo(this);

title.Value = "Exposure (auto)"; // 表示がすぐに変わる
```

## 必要なもの

- Unity 2022.3 以降
- Input System (`com.unity.inputsystem`)。Player Settings の `Active Input Handling` は `Input System Package (New)`。旧 Input Manager は使わない
- Unity 2023.2 より前では、uGUI (`com.unity.ugui`)。2022.3 の既定のテンプレートには入っている。依存には含めないので、ないときは Package Manager で足す

Unity 2023.2 より前の UI Toolkit が Input System の入力を受けるには、`EventSystem` と `InputSystemUIInputModule` が必要になる。シーンに `EventSystem` がないときは UitkImgui が作り、利用側の `EventSystem` があるときはそれを使う。実行中に利用側の `EventSystem` を足したときは、次の `Update` で切り替わるので、`EventSystem.current` を使う操作はそのあとに行う。利用側の `EventSystem` コンポーネントを `enabled = false` にしたときは、入力を止める意図とみなして代わりを作らないので、UitkImgui の UI も操作できない。

`EventSystem` を自分で用意する場合は、`Project Settings > UitkImgui` の `Create EventSystem` をオフにすると、UitkImgui は `EventSystem` を作らない。このとき Scripting Define Symbols に `UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM` が足される。このトグルは Unity 2023.2 より前の Editor にだけ出る。

## 値と通知

`UiValue<T>` は、値と変更の通知を持つ。

| メンバ | 意味 |
|---|---|
| `Value` | 値。同じ値を入れたときは通知しない |
| `Changed` | 値が変わったときの `event`。登録した時点の値は流さない |
| `Subscribe(onNext)` | 今の値をすぐに流し、その後の変更も流す。戻り値を `Dispose` すると外れる |
| `SetValueWithoutNotify(value)` | 通知せずに値だけを変える。パーツやウィンドウが持つ値に使うと、画面の表示も範囲への丸めも反映されないので、それらには `Value` に書く |

`Clicked` や `Seeked` などの `event` に登録したハンドラは、登録した側の MonoBehaviour が破棄されても残るので、`OnDestroy` で `-=` して外す。

`Subscribe` の戻り値に `.AddTo(this)` を付けると、その MonoBehaviour の破棄に合わせて外れる。パーツやウィンドウが破棄されるときは、中の購読もまとめて外れる。破棄済みの MonoBehaviour に付けると、すぐに外れる。

一度もアクティブになっていない GameObject は、破棄しても外れないことがある。`using R3;` を書いたファイルでも、MonoBehaviour への `.AddTo(this)` は、R3 の購読を含めてこのメソッドになる。そのような GameObject で R3 の購読を外すときは、`.AddTo(gameObject)` と書いて R3 の `AddTo` を使う。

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

実行中に適用した割り当ての上書き (binding override) は、Editor では Play を終えると消す。Edit モードで適用した上書きも消えるので、残す割り当ては Input Actions のアセットで変える。

## ホイールのスクロール量

窓、ジャンルのボタンの列、Log のスクロール量は、まとめて変えられる。既定値は、Unity 2023.2 以降が 9、それより前が 90。

```csharp
UI.MouseWheelScrollSize.Value = 30f;
```

## パーツ

すべてのパーツが `Label`、`IsVisible`、`IsInteractable` を持つ。値を持つパーツはさらに `Value` と `Current` を持つ。

| ジャンル | パーツ |
|---|---|
| 基本 | Button、RecordButton、Label、Toggle、Slider、IntSlider、Dropdown、TextField |
| マルチ・選択 | ButtonRow、SelectButtons、MultiSelectButtons、MultiToggle、Radio、MultiDropdown |
| 区切り・見出し | Separator、Header、Space、Foldout |
| 数値入力 | IntField、FloatField、Vector2、Vector3、Vector4、Color、RangeSlider、AnimationCurve |
| 表示 | ProgressBar、Image、Log |
| 再生 | Transport |

- `Value` は書き込みも購読もできる。Dropdown なら選んだ番号。
- `Current` はいま表示している文字列。読み取り専用。Dropdown なら選んだ項目の名前で、選択肢を入れ替えても追従する。
- MultiDropdown、MultiSelectButtons、MultiToggle の `Current` は、選ばれている名前の一覧。番号か名前が変わったときに通知する (同じ名前の選択肢があるので、番号も比べる)。選択肢にない番号の名前は含まない。MultiDropdown と MultiSelectButtons の `Value` に重複した番号を入れると、重複を除いた一覧に書き換わる。
- Dropdown は、`Select("B")` で名前を指定して選べる (その名前がなければ何もしない)。選択肢の入れ替えと選択を一度で行うには、`ReplaceOptions(options, selectedIndex)` を使う。
- MultiDropdown は、`Select("A", "C")` で選択を指定した名前だけにする (ない名前は無視し、引数がなければ全部外す。`List<string>` などの `IReadOnlyList<string>` も渡せる)。入れ替えは `ReplaceOptions(options, selectedIndices)`。
- 1 つのパーツは 1 か所にしか置けない。置いたパーツをもう一度 `Add` すると、同じ場所でも別の場所でも `InvalidOperationException` になる。破棄したパーツの `Add` は `ObjectDisposedException` になる。
- Add 系の引数は、固定値でも `UiValue<T>` でも渡せる (`Bindable<T>`)。
- Vector2、Vector3、Vector4 は、軸のラベル (X、Y、Z、W) を、`AddVector3(label, value, "Width", "Height", "Depth")` のように渡して変えられる。`AxisLabels` で、後からも変えられる。
- Dropdown の選択肢の名前は重複させない。UI Toolkit の `DropdownField` が、選択を文字列で扱うため。
- `AnimationClip` のカーブとキーは、ランタイムでは読めないため、パーツにしていない。
- AnimationCurve は、プレビューを押すと編集パネルが開く (キーが 2 つ未満のカーブは、開かない)。キーはドラッグで動かし、空いた所のダブルクリックで足し、キーのダブルクリックで消す。選んだキーのタンジェントは、ハンドルで動かす (左右は連動し、Alt を押している間は片側だけ)。編集のたびに、複製した `AnimationCurve` が `Value` に入る。表示範囲は、パネルを開いたときだけカーブに合わせる。キーは、いま表示している範囲の外へはドラッグで動かせないので、外へ動かすときは、先に縮小するか、time と value の欄に入力する。そのあとは、ホイールで拡大縮小、中クリックのドラッグで移動する (割り当ては「入力の割り当て」を参照)。
- `await button.OnClickAsync(token)` で、ボタンが押されるまで待てる (`Task`)。押される前にボタンが破棄されたときは、キャンセルになる。
- RecordButton は、録画の開始と停止に使うアイコンのボタン。停止中は赤い丸、`IsRecording` が true のあいだは四角になる。窓の中では幅いっぱいで 2 行分の高さ、上部バーでは 1 行の正方形になる。押すと `Clicked` が出るだけで、`IsRecording` は利用側が入れる。Button と同じく、`await recordButton.OnClickAsync(token)` で押されるまで待てる。見出しは持たないので、`Label` は表示されない。
- Transport は、先頭へ戻る・コマ送り・再生と一時停止・シークバー・タイムコード (`hh:mm:ss:ff`)・速度・ループを 1 つにしたパーツ。`Value` が現在時刻 (秒)。時刻を進めるのは利用側で、部品は進めない。`Speed` と `IsLooping` も、部品は値を持つだけで、速度やループを適用するのは利用側。UI の操作で時刻が変わったときだけ `Seeked` が出るので、毎フレーム `Value` へ書き込んでも、自分の書き込みと区別できる。コマ送りの 1 フレームは `1 / FrameRate` 秒。`IsRecordButtonVisible` を true にすると、再生の右に録画ボタンが出る (既定は非表示)。押すと `RecordClicked` が出るだけで、RecordButton と同じく `IsRecording` は利用側が入れる。録画中はボタンの背景が赤くなる。`IsRecording` を true にすると `IsPlaying` も true になり、false にすると false になる。録画中に一時停止やコマ送りなどで再生が止まると、`IsRecording` も false になる。このとき `RecordClicked` は出ないので、録画の停止は `IsRecording.Changed` で false を受けて行う。`await transport.OnRecordClickAsync(token)` で押されるまで待てる。

```csharp
private TransportPart transport;

private void Start()
{
    transport = window.AddTransport((float)director.duration, 30f);
    transport.Seeked += Seek;
    transport.IsPlaying.Changed += SetPlaying;
}

private void Update()
{
    transport.Value.Value = (float)director.time;
}

private void OnDestroy()
{
    transport.Seeked -= Seek;
    transport.IsPlaying.Changed -= SetPlaying;
}

private void Seek(float time)
{
    director.time = time;
    director.Evaluate();
}

private void SetPlaying(bool isPlaying)
{
    if (isPlaying)
    {
        director.Play();
    }
    else
    {
        director.Pause();
    }
}
```

## 画面の枠 (L 字の帯)

画面の左と上に、帯を置く。

- 左の帯にジャンルのボタンが縦に並ぶ。押すと、そのジャンルの窓名の一覧が、帯の右へ出る (上詰め)。選ばれているジャンルをもう一度押すと、一覧を閉じる。起動時は、どのジャンルも選ばれていない。
- ジャンルは `UI.AddGenre(name)` で作る。窓がなくてもボタンが出て、`genre.Dispose()` で中の窓ごと消える。同じ名前の `AddGenre` と `genre.AddWindow` は、すでにあるものを返し、ほかの引数は無視する。
- ジャンルと窓名は、`order` (`byte`) の小さい順に上から並び、同じ値は作った順になる。指定しないと中間の `UI.DefaultOrder` (128) になる。上へ寄せるときは 0、下へ寄せるときは 255 に近い値を指定する。作ったあとは `Order` で変える。`order` は保存しない。
- 上の帯に、現在時刻、アプリを起動してからの時間、FPS が出る。FPS は 0.5 秒ごとの平均。

```csharp
var camera = UI.AddGenre("Camera", order: 0);
var exposure = camera.AddWindow("Exposure");
var debug = camera.AddWindow("Debug", order: byte.MaxValue);
camera.Order.Value = UI.DefaultOrder;
```

上の帯には、窓と同じ Add 系で要素を足せる。足した要素は、組み込みの要素の右へ並ぶ。

```csharp
UI.StatusBar.AddLabel(playerName);
UI.StatusBar.AddButton("Pause").Clicked += Pause;
UI.StatusBar.Fps.IsVisible.Value = false; // 組み込みの要素は、IsVisible で消せる (Clock、Uptime、Fps)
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
- 作ったあとの窓の開閉を決めるには、`window.SetDefaultVisible(false)` を使う。開閉を保存した窓、帯の窓名のボタン、x、`IsVisible` への代入で開閉した窓、2 回目以降の呼び出しでは何もしないので、前回の開閉が残る。指定した開閉は保存しないので、ユーザが窓を開閉するまでは、窓を動かしたあとでも、あとで変えた既定値が反映される。

## 同じパネルにほかの UI がある場合

ドロップダウンの一覧は、窓の外 (パネルの直下) に出るため、そのスタイルはパネル全体に掛かる。ホストのアプリのドロップダウンも、同じ見た目になる。
ほかの UI と見た目を分けたいときは、UitkImgui だけの `PanelSettings` を使う (既定のまま)。

## サンプル

Package Manager の UitkImgui で Samples の Basic を Import し、`Basic.unity` を開く。R3 を入れたプロジェクトでは、Samples の R3 も Import して、`R3.unity` を試せる。

## R3 との連携

プロジェクトに R3 (`com.cysharp.r3`、`org.nuget.r3`) があると、アセンブリ `UitkImgui.R3` がコンパイルされる。R3 がなくても、本体は動く。

R3 は OpenUPM と Unity NuGet のレジストリーにある。入れるときは、`Packages/manifest.json` に次の `scopedRegistries` を足し、`dependencies` に `com.cysharp.r3` と `org.nuget.r3` を足す。

```json
"dependencies": {
  "com.cysharp.r3": "1.3.1",
  "org.nuget.r3": "1.3.1"
},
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

`using UitkImgui.R3;` を書くと、Add 系の引数に `ReadOnlyReactiveProperty<T>` を直接渡せる。固定値や `UiValue<T>` と混ぜてもよい。選択肢の名前は `ReactiveProperty<IReadOnlyList<string>>` で渡す。

```csharp
var title = new ReactiveProperty<string>("Exposure");
var max = new ReactiveProperty<float>(100f);
var exposure = window.AddSlider(title, 0f, max, 50f);
window.AddButton("Reset").OnClickAsObservable()
    .Subscribe(_ => exposure.Value.Value = 50f)
    .AddTo(this);
exposure.Value.AsObservable().Subscribe(value => Apply(value)).AddTo(this);
```

| 本体 | `UitkImgui.R3` の拡張 |
|---|---|
| `UiValue<T>` | `AsObservable()`、`ToReactiveProperty()` (双方向に同期する) |
| `IReadOnlyUiValue<T>` | `AsObservable()` |
| `ReadOnlyReactiveProperty<T>` から `Bindable<T>` | `ToBindable()` |
| `ButtonPart.Clicked`、`RecordButtonPart.Clicked`、`ButtonRowPart.Clicked` | `OnClickAsObservable()` |
| `TransportPart.Seeked` | `OnSeekAsObservable()` |
| `TransportPart.RecordClicked` | `OnRecordClickAsObservable()` |

これらの `Observable` は、パーツが破棄されても完了しない。

## 2.x からの移行

3.0.0 で、`UI.AddWindow` をなくした。ジャンルを作ってから、窓を足す。

```csharp
// 2.x
var window = UI.AddWindow("Camera", "Exposure", new Vector2(320f, 200f));

// 3.0.0
var window = UI.AddGenre("Camera").AddWindow("Exposure", new Vector2(320f, 200f));
```

ジャンルは、窓をすべて破棄しても帯に残る。消すときは `genre.Dispose()` を呼ぶ。保存した窓の位置・大きさ・表示状態は、そのまま引き継ぐ。

## 1.x からの移行

2.0.0 で、本体は R3 と UniTask に依存しなくなった。パッケージの依存として入っていた R3 と UniTask は、プロジェクトから外れる。R3 を使い続けるときは、[R3 との連携](#r3-との連携) のとおり `dependencies` に足して、`UitkImgui.R3` の拡張を使う。自分のコードで UniTask を使っているときは、`com.cysharp.unitask` も `dependencies` に足す。

| 1.x | 2.0.0 |
|---|---|
| `ReactiveProperty<T>` (`Value`、`Label` など) | `UiValue<T>` |
| パーツの `Visible`、`Interactable` | `IsVisible`、`IsInteractable` |
| `FoldoutPart.Expanded` | `IsExpanded` |
| `ReadOnlyReactiveProperty<T>` (`Current`) | `ReadOnlyUiValue<T>` |
| `Current.CurrentValue` | `Current.Value` |
| `button.OnClick`、`buttonRow.OnClick` | `event` の `Clicked` |
| `transport.OnSeek` | `event` の `Seeked` |
| `window.BoundsChanged` (`Observable<Unit>`) | `event Action BoundsChanged` |
| `UniTask OnClickAsync` | `Task OnClickAsync` |

```csharp
// 1.x
button.OnClick.Subscribe(_ => Save()).AddTo(this);
slider.Value.Subscribe(Apply).AddTo(this);

// 2.0.0 (本体だけ。event の登録は OnDestroy で -= して外す)
button.Clicked += Save;
slider.Value.Subscribe(Apply).AddTo(this);

// 2.0.0 (R3)
button.OnClickAsObservable().Subscribe(_ => Save()).AddTo(this);
slider.Value.AsObservable().Subscribe(Apply).AddTo(this);
```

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
