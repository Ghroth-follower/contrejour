[English](README.md) | [简体中文](README.zh-CN.md) | **日本語**

# Contrejour

[![VCC / ALCOM に追加](https://img.shields.io/badge/VCC%20/%20ALCOM%20%E3%81%AB%E8%BF%BD%E5%8A%A0-0b62c4?style=for-the-badge)](https://ghroth-follower.github.io/contrejour/?add)

**VRChat PC 版**向けのトゥーンシェーダーです。[lilxyzw/NonToon](https://github.com/lilxyzw/NonToon) 0.3.0 をもとに、NonToon の逆光表現を残したまま lilToon 風の 3 層の影を追加しています。
**非公式の改変版**であり、lilxyzw 氏とは関係ありません。不具合を原作者に報告しないでください。

- **逆光**：色、強さ、幅を調整できます
- **3 層の影（Tri Shade）**、**発光**、**ラメ**、**追加 MatCap**：必要なものだけ使えます
- **[lilToon 変換ツール](#liltoon-アバターの変換)**：アバター全体をワンクリックで変換。ファー、宝石、屈折にも対応し、元のファイルは変更しません
- **[明るさメニュー](#明るさメニュー)**：明るさ、ライトの角度、逆光などをゲーム内で調整できます

## インストール

Unity 2022.3 の VRChat Avatars プロジェクト（ビルトインレンダーパイプライン）が必要です。

1. 上のボタンを押して、リポジトリを VCC または ALCOM に追加します。何も起きない場合は、次の URL を手動で追加してください。

   ```
   https://raw.githubusercontent.com/Ghroth-follower/contrejour/vpm/vpm.json
   ```

2. プロジェクトのパッケージ管理で **Contrejour** をインストールします。NonToon と Shader Core も一緒にインストールされます。
3. マテリアルのシェーダーを `Contrejour` にします。マテリアル画面の Contrejour 独自の項目は英語と中国語のみです。

以前 `git clone` でインストールした場合は、Unity を閉じて `Packages/com.ghroth.contrejour` を削除してから、上の手順でインストールしてください。

## lilToon アバターの変換

シーンで**アバターを右クリック > Contrejour > Convert lilToon Avatar** を選びます。マテリアルだけを変換する場合は、Project ウィンドウでマテリアルかフォルダーを右クリック > Contrejour > Convert lilToon Materials を選びます。

- 変換前に、元のモデルを残すか確認します。残す場合、変換後のモデルはシーンに追加されるクローンで、元のモデルは非表示になるだけです。
- 新しいマテリアルは、元のマテリアルの隣の `Contrejour` フォルダーに保存されます。マテリアルを切り替えるアニメーションも自動で処理します。
- lilToon の影と逆光の値も変換されますが、既定ではオフです。必要な場合はマテリアル画面の一番上でオンにしてください。複数のマテリアルを選択してまとめて変更できます。
- 元と同じ見た目にしたい場合は、マテリアル画面の一番上の "Lighting Style" を `lilToon` にします。
- 変換後に新しいアニメーションを作った場合は、アバターを右クリック > Contrejour > Refresh after New Animations を実行してください。実行しないと、アニメーションでオンにした機能がゲーム内で動かないことがあります。

## 明るさメニュー

[Modular Avatar](https://modular-avatar.nadena.dev/) 1.13 以降が必要です。アバターを選択して `GameObject > Contrejour > Add Light Menu` を実行し、調整したい項目にチェックを入れます。アップロード時に自動で生成され、元のファイルは変更しません。

- 変換していない lilToon マテリアルも制御できますが、ライトの角度と逆光には対応していません。
- **Light Limit Changer と併用しないでください。** 互いに競合します。

## 困ったとき

| 症状 | 対処 |
|---|---|
| 逆光が出ない | ワールドのライトに影がありません。Advanced の "Backlight on Shadowless Lights" をオンにします |
| 逆光が太く、内側の縁も光る | ワールドに深度テクスチャがありません。Advanced の "Always Thin Backlight" をオンにするか、"Backlight Range" を下げます |
| 逆光が暗い | "Backlight Strength" と "Max Brightness" を両方上げます |
| 影の中が暗すぎる | "Min Brightness in Shadow" を上げます |
| 影の色が濃すぎる | "Shade" と "Tri Shade" はどちらか 1 つだけ使います |
| モジュールが有効にならない | `Tools > Contrejour > Advanced > Enable Recommended Modules` |
| MatCap、発光、ラメを増やしたい | マテリアル画面の `Select Modules` で、モジュールの後ろの数字を変えます |
| アニメーションでモジュールを切り替えられない | モジュールはオンのまま、強さ（Strength）をアニメーションさせます |

### 実験的・高負荷の項目

| 項目 | 説明 |
|---|---|
| 全方向の逆光（実験的） | 誰がどの角度から見ても逆光になります。正面は暗くなります |
| 外側だけの逆光（実験的・高負荷） | 明るさメニューの項目です。ほとんど光らないライトを追加し、逆光を常に外側の細い線にします。パフォーマンスランクは最高でも Poor です。人が多い場所ではオフにしてください |
| ファー、テッセレーション、屈折、視差（高負荷） | もともと負荷の高い効果です。不要な場合は通常版を使ってください |

## 既知の制限

- URP、Quest、Android には対応していません。ファー、宝石、屈折は `Contrejour Plus` だけの機能です。
- lilToon Lite は変換しません。先に lilToon で通常版に切り替えてください。改造版の lilToon は標準部分だけを変換します。
- 変換ツールは lilToon 2.4.1 を基準にしています。
- lilToon 専用のツール（テクスチャ最適化、マテリアル結合など）は `Contrejour Plus` を認識しないことがあります。

シェーダーを変更・拡張する場合は [Tools~/README.md](https://github.com/Ghroth-follower/contrejour/blob/main/Tools~/README.md)（英語）を参照してください。

## ライセンス

この改変版は NonToon の zlib ライセンスを引き継ぎます。[LICENSE](LICENSE) を参照してください。`Shaders/Plus` 内の lilToon のソースと、lilToon から移植した部分は MIT ライセンスです。[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) を参照してください。
