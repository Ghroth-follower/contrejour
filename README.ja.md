[English](README.md) | [简体中文](README.zh-CN.md) | **日本語**

# Contrejour

[![VCC / ALCOM に追加](https://img.shields.io/badge/VCC%20/%20ALCOM%20%E3%81%AB%E8%BF%BD%E5%8A%A0-0b62c4?style=for-the-badge)](https://ghroth-follower.github.io/contrejour/?add)

**VRChat PC 版**向けのトゥーンシェーダーです。[lilxyzw/NonToon](https://github.com/lilxyzw/NonToon) 0.3.0 をもとにしています。
**非公式の改変版**であり、lilxyzw 氏とは関係ありません。不具合を原作者に報告しないでください。

*Contre-jour* は写真用語で「逆光」を意味します。NonToon の逆光表現を残したまま、lilToon 風の 3 層の影と、重ねがけできるスロットを追加することを目指しています。

## 機能

| モジュール | 内容 |
|---|---|
| Tri Shade（3 層の影） | lilToon から移植。3 層の色、境界、ぼかし、境界色、色テクスチャ、マスク、AO、顔用 SDF に対応し、逆光の縁を暗くしすぎません |
| 追加 MatCap | 重ねがけできるスロット。通常 / 加算 / スクリーン / 乗算 |
| Emission（発光） | 重ねがけできるスロット。HDR、スクロール、点滅、暗い場所だけの発光 |
| Glitter（ラメ） | 重ねがけできるスロット。lilToon から移植。視線による明滅、ランダムな大きさと色、形状テクスチャ |
| 本体 | 逆光の色 / 強さ / 幅、影なし平行光での逆光、明るさの下限と上限 |
| [lilToon からの一括変換](#liltoon-からの一括変換) | アバター全体または個別のマテリアル。ファー、宝石、屈折にも対応し、元のファイルは変更しません |
| [明るさメニュー](#明るさメニュー) | ゲーム内で明るさの下限 / 上限、ライトの角度、逆光、モノクロ化、彩度、色温度、発光を調整。Light Limit Changer に近い機能です |

NonToon 付属のモジュール（ディテール、スペキュラ、リムライト、Ramp の影など）もそのまま使えます。

## インストール

Unity 2022.3 とビルトインレンダーパイプライン（VRChat Avatars プロジェクト）が必要です。

1. 上のボタンを押して、リポジトリを VCC または ALCOM に追加します。何も起きない場合は、次の URL を手動で追加してください（VCC では Settings > Packages > Add Repository）。

   ```
   https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json
   ```

2. プロジェクトのパッケージ管理で **Contrejour** をインストールします。NonToon と Shader Core 0.3.0 も一緒にインストールされます。
3. プロジェクトを開き、マテリアルのシェーダーを `Contrejour` にします。推奨モジュールは初回インポート時に有効になります。ならない場合は `Tools > Contrejour > Enable Recommended Modules` を実行してください。
4. マテリアル画面上部の Language で表示言語を選べます。Contrejour 独自の項目は英語と中国語のみです。

**以前 `git clone` でインストールした場合：** Unity を閉じ、`Packages/com.ghroth.contrejour` フォルダーを削除してから上の手順でインストールしてください。マテリアルの参照は維持されます。

NonToon から切り替えたマテリアルは設定を引き継ぎます。切り替える前にバックアップしてください。

**更新：** VCC または ALCOM で Contrejour の新しいバージョンを選びます。

**表示言語：** 変換ツールと明るさメニューは日本語、英語、中国語に対応しています。既定ではマテリアル画面の Language 設定に従い、変換ツールのウィンドウと明るさメニューのコンポーネントの一番上で個別に選ぶこともできます。メニューのコマンド名は英語（中国語併記）です。

## lilToon からの一括変換

シーンで**アバターを右クリック > Contrejour > Convert lilToon on Avatar**（アバター全体を変換）を選びます。マテリアルだけを変換する場合は、Project ウィンドウでマテリアルかフォルダーを右クリック > Contrejour > Convert lilToon Materials（lilToon マテリアルを変換）を選びます。

- 新しいマテリアルは、元のマテリアルの隣の `Contrejour` フォルダーに保存されます。元のマテリアル、アニメーション、コントローラーは変更されません。
- マテリアルを切り替えるアニメーションは複製され、新しいマテリアルを参照します。値を変えるアニメーションは、プロパティ名が lilToon と同じなのでそのまま動きます。
- シーン内のモデルを変換するときは、**元のモデルを残すかどうか**を確認します。残す場合、変換後のモデルは `… (Contrejour)` という名前のクローンとして追加され、元のモデルは非表示になるだけです。残さない場合は、モデル自体を変換します。
- シーンの変更は Ctrl+Z で戻せます。アバターを右クリック > Contrejour > Restore Original Materials（変換前のマテリアルに戻す）でも戻せます。
- 変換後のレポートに、既定でオフの機能と変換できなかった内容が表示されます。「新旧比較」ボタンで、新旧のマテリアルを同じライトで比較できます。

変換後のマテリアルは `Contrejour Plus/…` シェーダーを使います。通常版の lilToon シェーダーそれぞれに対応版があります。Contrejour 独自の設定はマテリアル画面の一番上にあります。

| 設定 | 効果 |
|---|---|
| Lighting Style | `Contrejour`（既定）は NonToon のライティングと逆光、`lilToon` は元と同じ見た目 |
| Use lilToon Shade in Contrejour Style | 既定でオフ。色や境界などの値は変換済みなので、オンにするだけで使えます |
| Use lilToon Backlight in Contrejour Style | 既定でオフ。Contrejour の逆光と役割が重なるためです |

この 3 つは右クリックメニューにもあり、選択した複数のマテリアルやアバター全体をまとめて切り替えられます。

- **変換後に作ったアニメーション**でオフの機能をオンにする場合は、アバターを右クリック > Contrejour > Update Animated Features（アニメーションで使う機能を更新）を実行してください。実行しないとゲーム内で反映されません。
- **追加スロット**（MatCap×2、発光×2、ラメ×1）は lilToon 本来の機能のあとに適用されます。数は `Select Modules` で変更できます。

## 明るさメニュー

Light Limit Changer はこのシェーダーに対応していないため、専用のメニューを用意しています。[Modular Avatar](https://modular-avatar.nadena.dev/) 1.13 以降が必要です。

1. アバターを選択し、`GameObject > Contrejour > Add Light Menu`（明るさメニューを追加）を実行します。
2. 使う項目にチェックを入れます。既定では明るさの下限と上限だけがオンです。項目ごとに範囲、初期値、保存、同期を設定できます。
   「ゲーム内メニューの言語」で VRChat 内の表示言語を選べます。「自動」はアップロード時のエディターの表示言語です。
3. アップロード時または Play モードに入ったときにメニューが生成されます。元のファイルは変更されません。

Contrejour、Contrejour Plus、未変換の lilToon をまとめて調整するため、アバター全体が同じように変化します。メニューを操作しない間は、マテリアル本来の値のままです。同期パラメーターは既定で 17 bit、すべてオンで 85 bit です。

- **ライトの角度**は専用のサブメニューで、個別のスイッチがあります。オフの間は、ワールド本来の方向のままです。
  - 「プレイヤー基準」がオフのときは角度がワールドに固定されます。オンにするとライトが自分と一緒に回り、0° が正面、90° が右、±180° が背後です。
  - コンポーネントの「ワールド基準」の動作は、固定方向のほかに、ワールド本来のライトの回転も選べます。
  - 自分の体が落とす影は回転できないため、角度を変えるほど薄くなります。未変換の lilToon マテリアルは非対応です。
- **逆光**は専用のサブメニューで、スイッチ、強さ、**全方向の逆光**（実験的）があります。誰がどの角度から見ても逆光になります。マテリアルにも同じ設定があります。縁を目立たせるため正面は暗くなり、"Front Brightness with Backlight from Every Angle" で調整できます。ライティングスタイルが `lilToon` のマテリアルは非対応です。
- **Light Limit Changer と併用しないでください。** 同じプロパティを取り合います。
- アニメーションは Renderer のすべてのマテリアルスロットに作用します。スロットごとに明るさの制限が違う場合は、最初のスロットの値に統一されます。

## 使い方のヒント

- **2 種類の影：** "Shade"（NonToon の Ramp）と "Tri Shade" は、どちらか一方だけを使ってください。両方使うと暗くなりすぎます。
- **ライトの方向：** `0` は正面が明るい NonToon の見た目、`1` は明暗がはっきりした lilToon に近い見た目です。
- **真っ黒な影：** 環境光のないワールドで、光が背後、真上、真下から当たると全体が黒くなることがあります。"Shadow Light Min" は平行光の一部を残します（既定 0.1、0 で NonToon と同じ）。"Received Shadow Strength" で体に落ちる影を薄くできます。
- **逆光：** 既定値は NonToon と同じです。逆光が出ない場合、ワールドの平行光に影がない可能性があります。"Backlight on Shadowless Lights" をオンにしてください。
- **逆光の幅：** 深度テクスチャがあるワールドでのみ有効です。ない場合は逆光の範囲で調整します。
- **逆光の強さ：** 最終的な明るさは上限で制限されます。縁を 1 より明るくするには、上限も上げてください。
- **ゲーム内アニメーション：** モジュールとスロットのオン / オフはコンパイル時のキーワードなので、アニメーションでは変えられません。スロットはオンのまま、**強さ**をアニメーションさせてください。
- **フォールバック：** マテリアルの保存時に、メインテクスチャが VRChat のフォールバック用に自動でコピーされます。古いマテリアルは `Tools > Contrejour > Sync VRChat Fallback` でまとめて更新できます。

### lilToon の影の値を手動で写す

| lilToon | Tri Shade |
|---|---|
| 影 1 / 2 / 3 の色、境界、ぼかし、ノーマルマップ強度 | 同じ項目に同じ値 |
| 境界の色 / 範囲 | Border Color / Border Range |
| コントラスト（`_ShadowMainStrength`） | Contrast |
| 環境光の強さ（`_ShadowEnvStrength`） | Environment Lift |

そのうえでライトの方向を `1` にすると、元の見た目に最も近くなります。

## カスタマイズ

- **スロット数：** マテリアル画面の `Select Modules` で、モジュールの後ろの数字を変更します。増やすと画面は長くなりますが、オフのスロットは負荷になりません。
- **モジュールの追加：** `Shaders/Modules` のフォルダーを複製し、`uniqueID` を変更します。書き方は [Shader Core のドキュメント](https://github.com/lilxyzw/Shader-Core/tree/main/docs)を参照してください。
- **本体が提供する追加データ**（影より後のフェーズで使用可能）：`cd.rawL` は補正前のライト方向、`cd.backlight` は逆光の縁が占める割合、`cd.dimmed` は逆光で暗くなった割合です。先に `#if defined(CONTREJOUR_BODY)` で確認してください。

`Shaders/Plus` は自動生成なので、直接編集しないでください。`cj_light.hlsl`、`cj_modules.hlsl`、または `Tools~` のスクリプトを変更し、`python3 Tools~/build_plus.py <lilToon のリポジトリ>/Assets/lilToon` を実行します。

モジュールを書くときの注意点：

- `properties.hlsl` にはコメントを書けません。複数スロットのモジュールでは Box と Foldout も使えません。
- プロパティ名を行末に置かないでください。同じ名前を続けて使うときは、間に 2 文字以上必要です（`_A*_A` ではなく `_A * _A`）。守らないと置換されません。
- `befores` / `afters` に書くのはモジュールの**表示名**です。ドキュメントにある uniqueID ではありません。
- `sd.postadd` に加算する処理は `#if !defined(UNITY_PASS_FORWARDADD)` で囲んでください。囲まないとリアルタイムライトの数だけ重複します。

## 既知の制限

- URP と Quest / Android には対応していません。ファー、宝石、屈折は `Contrejour Plus` にのみあります。
- lilToon Lite は変換されません。先に lilToon 側で通常版に変更してください。改変版 lilToon は標準部分だけが変換され、残りはレポートに表示されます。
- 変換は lilToon 2.4.1 を基準にしています。新しいバージョンで追加、変更された効果は見た目が異なる場合があります。
- lilToon を個別に判定するツール（テクスチャ最適化、マテリアル結合など）は、`Contrejour Plus` を認識しない場合があります。
- 落ち影は NonToon と同じくライトを直接暗くするため、Tri Shade の色は使われません。
- NonToon の `Lighten` モジュールで "As Emission" をオンにすると、追加のリアルタイムライトごとに重複して加算されます。発光には Emission モジュールを使ってください。

## ライセンス

この改変版は NonToon の zlib ライセンスを引き継ぎます。[LICENSE](LICENSE) を参照してください。`Shaders/Plus` 内の lilToon のソースと、lilToon から移植した部分は MIT ライセンスです。[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。
