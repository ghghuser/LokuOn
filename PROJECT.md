# LokuOn 引き継ぎメモ（Claude用・新しいチャットはまずこれだけ読む）

最終更新: 2026-11-24 / 最新コミットは `git log -3` で確認 / Actionsビルド成功、自己テスト320件成功、SonarQube Cloud の Issues は 0 件(167件から)。

## 0-A. 最重要ルール(2026-11-24 ユーザー指示。必ず守る)
- **GitHub Codespaces は使わない**(今月の無料枠を100%超過)。新規作成・起動はしない。必要になりそうなら作業前にユーザーへ知らせる。ビルド・テストは GitHub Actions、編集はリポジトリへの直接コミット(またはPR)。ユーザーがローカルで何か実行する必要があるときは、初心者向けに1ステップずつ書く。ユーザーは Codespaces を自分で作ったことがなく、プログラミングは全て Claude に任せている。残っている Codespace に気づいたら、停止・削除を提案する(このセッションからは `gh codespace list` が使えず確認できなかった)。来月以降に使う場合: 最小の2コア、終わったら停止、不要なら削除(削除前にブランチへpush)、Prebuild禁止、重いビルド/テストは Actions へ。
- **トークンの節約**: ユーザーは他のAIも使っていてトークンに限りがある。作業は一度にまとめ、ログは必要な部分だけ読み、不要な確認や長い説明は避ける。
- **PR運用は採らない(2026-11-24 決定。ユーザーは「任せる・節約できる形で」)**: 通常どおり main へ直接 push。PRのたびに Greptile/CodeRabbit が走ると消費が増えるため。ユーザーが明示したときだけPRを作る。CodeRabbit はGitHub連携済みだが、PRを作ったときだけ動く(mainへの直接pushでは動かない)。Greptile も連携済み(ユーザーが開発の参考として導入)。

## 0-B. 2026-11-24 時点の作業のまとめ(SonarQube対応)
- `.github/workflows/sonar.yml`(SonarQube Cloud の解析。キー ghghuser_LokuOn / 組織 ghghuser。Secrets の SONAR_TOKEN 使用。mainへのpushとPRで動く。ビルド失敗は失敗扱い)。`.github/workflows/sonar-issues.yml`(手動実行。未解決 Issues・ルール別件数・最後の解析のコミット・メトリクス・Hotspots を Actions のログに出し、`sonar-issues.json` を Artifact に保存)。
- Issues の確認手順(SonarCloud はこのコンテナから直接見られない): `gh api -X POST repos/ghghuser/LokuOn/actions/workflows/sonar-issues.yml/dispatches -f ref=main` → 40秒ほど待つ → `gh run list --workflow sonar-issues.yml --limit 1` で id を得て `gh run view <id> --log` を読む。(`gh workflow run` は GraphQL が塞がれていて失敗する。REST の `gh api` を使う。)
- 167件(BLOCKER1/HIGH2/MEDIUM156/LOW8)を 0 件にした。真の指摘は直した: Routing.Process の引数を `IReadOnlyList<float[]>` に(S2368)、単一起動のハッシュを SHA256 に(S4790)、`RescanFiles` を `async Task` に(S3168)、build.yml の softprops/action-gh-release を SHA 固定(S7637)、Fp.Eq(src/LokuOn.Core/Fp.cs)で小数の比較(S1244)、P/Invoke を `LibraryImport` に(partial化、App/Audio の csproj に AllowUnsafeBlocks)、正規表現を `GeneratedRegex`(タイムアウト付き)に、Array.Empty・static readonly 配列・Substring→Span・explorer.exe の絶対パス・テストを名前空間 `LokuOn.SelfTest` に ほか。
- **誤検知として除外**(sonar.yml の `sonar.issue.ignore.multicriteria`): e1 S1244 を tests/**(正確な値の一致を確かめるテスト)、e2 S2245 を tests/**(種固定の乱数)、e3 S6549 を FfmpegTools.cs(設定画面で本人が指定したffmpegパスを調べるだけ)。新しい指摘が増えたら、まず真の問題か誤検知かを見分ける。
- **実機未確認(Windowsのみで動く部分)**: LibraryImport化した呼び出し(ホットキー登録/解除・タイトルバーの明暗とMica/アクリル・スリープ防止・トレイアイコンの破棄)、単一起動のハッシュ変更(旧版と新版の同時起動は一度だけ検出されない)、一覧の読み込み(RescanFiles)、小数の比較(Fp.Eq。1e-9以内で同じ扱い)。コンパイルとCoreの自己テストは通っている。
- 11/9〜11/18 に追加: ニューモーフィズム・ダーク(テーマ `softdark`、Themes/SoftDark.xaml)、一覧の絞り込み欄、PCM変換の高速化、ファイル名・日付フォルダ名の「？」ウィンドウ(VariableEditorWindow/VariableHelp)、ホットキー欄のキー入力(HotkeyCapture)、一時停止ホットキー(既定 Ctrl+Alt+F11)、ツールチップ、FFmpeg取得の再試行と6形式の実エンコード検査(n8.1 LGPL → master LGPL → gyan GPL)。**これらも実機未確認**(見た目・操作感)。
- 比較用の別リポジトリ: ghghuser/LokuOnX(ユーザーの別アプローチ版、公開。出力・エフェクトは無し)。互いの良い点を取り入れてよいとの指示。見送り: 履歴/フォルダのタブ、インジケーター(常時)=「入力確認」と同じ。未決(ユーザーに預けたまま): CIの自己テストを失敗でビルドを止めるか(今は continue-on-error)、`ffmpeg\LICENSE.txt` を同梱するか。
- 環境のメモ: Core のテストは Linux で `apt-get install -y dotnet-sdk-8.0` のあと、オフライン用の空のNuGet設定(`<packageSources><clear/></packageSources>`)で `dotnet restore`、`dotnet run --project tests/LokuOn.SelfTest -c Release`(ffmpeg がPATHに必要)。WPF/Audio はActionsだけ。コンテナが消えたらやり直し。

## 0-C. 進行ログ(中断対策。作業の区切りごとに1〜3行で更新して push。新チャットはここから再開する)
- 2026-11-27: 新チャット開始。PROJECT.md/SUMMARY 読了、0-D 取り込み済み(コミット1814679)。
- 2026-11-27: 未対応1・2(LICENSE・バージョン自動化)はビルド成功(コミット後の run 45932528204)。実機未確認。
- 2026-11-27: 未対応4・5に着手(ユーザー選択=「保存のみ」): ⚙に「設定をバックアップ(ZIP)」(Core/SettingsBackup.cs、復元は手動で上書きコピーと⚙ヘルプに記載)、起動失敗時は lokuon-crash.log に記録して終了(App.xaml.cs)。自己テスト320件成功(Linux)。**次の一歩**: Actions のビルド成功を確認 → ユーザーに報告 → 次の項目(未対応3,6,7)を確認。
- 2026-11-27: 未対応4・5はビルド成功・Sonar 0件・自己テスト320件(実機未確認)。
- 2026-11-27: 文言の外出し(未対応3)の計画を docs/PLAN-localization.txt に作成。ユーザーの決定: ①ja.ini は「exe に埋め込み+exe 横の Lang\ja.ini を優先」 ②文体は**体言止め中心**(例「録音開始」「保存失敗」「確認が必要」。です・ます調にしない。移すときに同時に直す)。
- 2026-11-27: **段階0 実装(push済み・ビルド確認待ち)**: Core/Loc.cs・Core/Lang/ja.ini(埋め込み)・App/TExtension.cs(`{ui:T キー}`)・tests/LocTests.cs(キーの整合検査)。見本として AppInfoWindow(⚙)を全文言移行(info.* の34キー)。自己テスト334件成功(Linux)。**次の一歩**: ビルド成功を確認 → ユーザーに実機確認を依頼(⚙の見た目が前と同じ・文言が体言止めに変わっていること) → 実機OKなら段階1(MainWindow.xaml の137か所)へ。段階の一覧は PLAN-localization.txt。
- 2026-11-27: 段階0はビルド成功・Sonar 0件(実機確認は依頼済み・結果待ち)。ユーザー指示「実機確認を待たず先に進めてよい」。sonar-issues の Artifact が増え続ける問題を修正(sonar-issues.yml: retention 1日+直近2件だけ残す整理。既存の古い4件は削除済み)。
- 2026-11-27: **段階1 実装(push済み・ビルド確認待ち)**: MainWindow.xaml の日本語(132キー)を `{ui:T main.…}` に移行(ja.ini の [main])。ツールチップ等は体言止めに書き換え済み。コードで設定する文言(MainWindow*.cs。録音ボタンの切替など)は段階3。自己テスト334件成功。**次の一歩**: ビルド成功を確認 → 段階2(OutputWindow / OutputFxWindow / EffectWindow / VariableEditorWindow / VariableHelp / PromptWindow ほか小さなウィンドウ)。実機確認は段階0〜2をまとめて依頼する(メイン画面の見た目が前と同じ・文字がキー名のままでない・ツールチップが出る)。
- 2026-11-27: 段階1はビルド成功・Sonar 0件。**段階2 実装(push済み・ビルド確認待ち)**: OutputWindow / OutputFxWindow / EffectWindow / VariableEditorWindow / VariableHelp / PromptWindow / HotkeyCapture の日本語(107キー、ja.ini の [windows])を Loc.Get へ。体言止めに書き換え済み。クラッシュログ(WriteCrashLog)の文は技術ログなので対象外。HotkeyCapture.Tip は const から static プロパティに変更。**次の一歩**: ビルド成功を確認 → 段階3(MainWindow の .cs 群: Settings / xaml.cs / Files / Output / Fx / Help / Tray)。段階3の後で、段階0〜3の実機確認をまとめて依頼。
- 2026-11-27: 段階2はビルド成功。**段階3 実装(push待ち→ビルド確認待ち)**: MainWindow.Settings/xaml/Files/Output/Fx/Help/Tray の日本語(約176キー、ja.ini の [code])を Loc.Get へ。体言止めに書き換え済み。MainWindow.Tray の HotkeyHintText は const から static プロパティへ。トレイの録音判定(`StartsWith(Loc.Get("tray.08"))`)は表示文との結合に注意(ja.ini にコメント)。LocTests の {n:書式} 対応。自己テスト334件成功。**次の一歩**: ビルド成功と Sonar を確認 → 段階4(Core・Audio の画面に出るメッセージ)。段階3の後で、段階0〜3の実機確認をまとめて依頼(メイン画面・出力・FX・ファイル一覧・⚙・トレイの文言が崩れていない/キー名のままでない)。
- 2026-11-27: 段階3はビルド成功・Sonar 0件。**段階4 実装(push待ち→ビルド確認待ち)**: Core・Audio のエラー/状態/ログ文(約80キー、ja.ini の [core])を Loc.Get へ。ini コメント・ファイル名の仮名・保存される識別子・EQプリセット名は意図的に対象外(docs/PLAN-localization.txt の「進捗」に一覧)。自己テスト334件成功。**次の一歩**: ビルド成功と Sonar を確認 → ユーザーに実機確認を依頼(段階0〜4) → 段階5(英語化・⚙の言語項目。任意)はユーザーの判断を待つ。
- 2026-11-27: 段階4はビルド成功・Sonar 0件。ユーザー指示: 小さな保留(E)は一任 → 自己テスト失敗でビルド停止+FFmpeg LICENSE 同梱を実施。F(文体の統一)を実施: 残っていた です・ます調21件を体言止めに修正し、LocTests に文体検査を追加。起動時ダイアログ(App.xaml.cs)3件も外出し(app.*)。ビルド成功・自己テスト335件成功。**次の一歩**: ユーザーの実機確認(段階0〜4+E)の結果待ち。任意の段階5(英語化)はユーザーの判断待ち。
- 2026-11-27: 保留の「1秒ずれ」を修正(録音中の経過表示を四捨五入に統一。MainWindow.xaml.cs の Hms)。Ogg圧縮率は仕様(対応不要)と整理。**次の一歩**: ビルド確認 → ユーザーへ報告(実機確認: 録音を止めた直後の経過時間と、一覧の長さが一致)。
- 2026-11-28: **段階5(英語化)実装(push待ち→ビルド確認待ち)**: Core/Lang/en.ini(549キー全訳)、Loc.Init(言語)・AppSettings.Language・PeekLanguage(起動時に画面を作る前に読む)、⚙の言語欄、EQ帯域/プリセット名・組み込みテンプレート名は表示だけ翻訳(保存・判定の名前は日本語のまま)。LocTests に英語の検査(全キー網羅・{n}一致・日本語混入なし・トレイ判定の先頭一致)。自己テスト341件成功。**次の一歩**: ビルド成功と Sonar を確認 → ユーザーに実機確認を依頼(⚙で English に切替→再起動→英語で崩れ・切れがないか)。
- 2026-11-30: ユーザー報告: 段階5(英語化)の実機確認5項目=OK(⚙の言語切替・再起動後の英語表示・文字切れなし・録音/トレイ・日本語へ戻す・設定維持)。段階0〜4とE・バックアップ・1秒ずれの個別の実機結果は未報告(未確認のまま)。**次の一歩**: ユーザーの指示待ち(新機能は自分から始めない)。
- 運用: 大きな作業は小さな単位に分け、1単位ごとに「コミット+この欄の更新」をする。途中で切れても、ここを読めば続きから進められる。同じ依頼を受け取ったら、まずこの欄で完了済みか確認し、やり直さない。

## 0-D. 開発方針(ユーザー提供の共通ルールの要点。2026-11-27 取り込み。原文のチェックリストは必要なときだけユーザーに求める)
- 進め方: 仕様の正は PROJECT.md 1か所。1回の変更は小さく、ビルドが通るたびにコミット。動作確認は5項目以内のチェックリスト(「前回のNGが直ったか」を入れる)、返答は「OK/NG+一言」、エラーはログの error 行だけ。確認項目は「見た目」と「動作」に分け、見た目は画像添付。各段階の最初に未確定事項をまとめて1回だけ質問。
- リポジトリ: 直下は最小に保つ(現在 .github/src/tests/docs/PROJECT.md/README.md)。README の開発者向け説明は最下段に簡素に。ワークフローの権限は最小、サードパーティActionはSHA固定。
- Actions・成果物: 成果物は直近2件だけ(実装済み)。docs/・.md・.txt だけの変更ではビルドしない(実装済み、タグは対象外)。ZIPの二重化をしない、展開後の直下は最小(現状は `LokuOn\` 直下に exe と ffmpeg)。
- アプリ: ダークテーマ(実装済み)。設定のバックアップ(現状は settings.ini の `.bak` 自動作成+Presets のコピー案内のみ)。文体は「話し言葉を避ける・体言止め可・命令文を避ける」。エラーは原因の近くに赤文字、確認だけダイアログ。色の意味は 緑=動作中/黄=注意/赤=エラー。
- ライセンス・秘密: 商用利用禁止・再配布禁止のライセンスを GitHub とアプリの両方に付ける(LICENSE をルート+README+バージョン情報+配布物 LICENSE.txt)。第三者部品(FFmpeg=LGPL、NAudio=MIT)は各自のライセンスのまま。公開リポジトリは技術的にフォーク・閲覧を止められない(本気で防ぐなら非公開)。トークン類はコード・ini・README に書かない(Actions の Secrets のみ)。
- 最終確認(完成前): 動作・セキュリティの穴、バグの出そうな箇所を、数回に分けて念入りに点検する。長時間・異常系(デバイスを抜く、ディスク満杯、24時間)の確認は最後にまとめる。
- **未対応(ユーザーの仕様にあるが、現状のリポジトリにまだ無いもの。着手は必ずユーザーに確認)**:
  1. (実装済み・ビルド確認待ち 11/27)LICENSE・README・バージョン情報・配布物 LICENSE.txt
  2. (実装済み・ビルド確認待ち 11/27)バージョン自動化。実機未確認: ⚙に「バージョン 1.0.x.y」、exeのプロパティの詳細
  3. (段階0〜5 実装済み 11/27〜28。段階5の実機確認5項目=OK 11/30)文言の外出し+英語化。⚙に「言語 / Language」(日本語・English、再起動後に反映、settings.ini の Language)。en.ini は ja.ini の全キーを網羅(自己テストで検査)。意図的に日本語のまま: ファイル名の仮名「録音」「録音中」、ini のコメント、プリセット識別名。詳細は docs/PLAN-localization.txt
  4. (実装済み・ビルド確認待ち 11/27。保存のみ・復元は手動)設定バックアップ。実機未確認: ⚙のボタン、保存ダイアログ、ZIPの中身
  5. (実装済み・ビルド確認待ち 11/27)起動失敗時に lokuon-crash.log へ記録して終了(ログ自体は従来から有り)。実機で再現するのは難しく未確認
  6. (実装済み 11/27)文体の統一=体言止め。自己テスト(LocTests)で ja.ini の です・ます調を検出
  7. (実装済み 11/27・ユーザー一任)自己テスト失敗でビルドを止める(build.yml から continue-on-error を削除)/ FFmpeg の LICENSE を ffmpeg/LICENSE.txt として同梱(アーカイブに無い場合は警告のみ)。実機未確認: 配布物に ffmpeg/LICENSE.txt
- アイコン: `src/LokuOn.App/Assets/LokuOn.ico` を差し替えれば変更できる(実装済み)。

## 0. いまの状態と、続きの着手方法(最初にここを読む)
- **追加機能(出力・ルーティング・エフェクト)の計画は、段階1〜6まで全部終了**(段階6=VSTは調査のみで、実装は保留)。ユーザーが次に何を言うかで着手する。自分から新機能を始めない。
- 最重要の資料: `docs/SUMMARY-additions.txt`(追加機能以降の実装まとめ。仕様・工夫・注意点・確認状況・保留事項。**まずこれを読む**)。ほかに `docs/DECISIONS-summary.txt`(決定事項)、`docs/SPEC-output-routing.txt`(元の仕様)、`docs/SPEC-waveform.txt`(波形表示の仕様)、`docs/INVESTIGATION-vst.txt`(VST調査)。
- 実機確認の状況: 段階1〜4・パラメトリック/ローカット・出力中の録音開始/終了(途切れ修正)は確認済み。**確認の報告がまだ**: 段階5(出力ごとのFX・リミッター)、ノイズゲートの聞こえ方、🔊ボタンのダブルクリック。**保留(最後まで)**: 録音中に出力デバイスを抜いたときの挙動。
- 保留・再検討: ①VST対応(別プロセスのヘルパー方式を推奨。再開時は「使いたいプラグイン」「録音側のみでよいか」「6a試作に進むか」を確認) ②簡単モニター(不要の可能性が高い。聞かれたら SUMMARY の7章で答える) ③ニューモーフィズム風スキン、ASIO実機確認(従来からの保留)。
- ユーザーの傾向: 実機テストの結果を番号付きで返してくれる。画面の見た目には具体的な要望が出る(参考画像を添付することもある)。大がかりなものは先に相談、小さなものは直して報告。リスクのある変更(録音の経路など)は「慎重に」と言われる。
- 新チャットの手順: ①`add_repo`(ghghuser/LokuOn, access=push)→clone ②この文書と docs/SUMMARY-additions.txt を読む ③Linuxで検証できるのは Core のみ(`tests/LokuOn.SelfTest`)。WPF/Audio は Actions でのビルドが唯一の確認 ④push後は `gh run list` でビルド成功を確認してから報告する。

## 1. 目的と運用
- Windows 11 用の自作録音アプリ（用途は自分用）。ユーザー(お嬢)はローカル開発環境なし。**Claudeがこのリポジトリを直接編集→push→GitHub Actionsでビルド**。ユーザーは Actions の Artifacts(`LokuOn-win-x64`) をDLして実機テストし、結果を報告する。
- リポジトリ: https://github.com/ghghuser/LokuOn （非公開）。新チャットでは `add_repo`（owner=ghghuser, repo=LokuOn, access=push）→ clone。コンテナは消えることがある。
- 返答は日本語。大きな作りは先に質問、小さな修正は直接直して push。**実機で動かせない部分（WPF画面）は「未確認」と正直に報告**する。
- コミット文末: `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>` と `Claude-Session: <現セッションURL>`。

## 2. 仕様の正（2026-11-03 簡潔版）
- C#/.NET WPF、自己完結の単一exe、ポータブル、UI日本語。録音=NAudio(WASAPI)、書き出し=同梱FFmpegへパイプで直接エンコード。
- ZIP: `LokuOn\LokuOn.exe` + `LokuOn\ffmpeg\ffmpeg.exe`（実行時に settings.ini / Presets\ が横にできる）。
- 入力: マイク🎤とスピーカー🔊(ループバック)を同じ一覧、既定に＊、「既定のデバイス(追従)」。**最大4台**、ミックス1ファイル/別ファイル、デバイス別ゲイン −30〜+20dB、メーター、クリップ警告。
- 形式: flac(既定)/mp3/aac(.m4a,.aac)/wav/ogg(Vorbis)/opus。音質: ビットレート・周波数・チャンネル・圧縮率(flac0-12, mp3 0-9, opus 0-10。ogg=設定なし)。
- 24時間で強制分割、一時停止/再開、デバイス切断でも同一ファイル継続(無音補填)、異常終了の復旧(`_restored`)、スリープ防止(既定ON)、ディスク1GB未満で警告/100MB未満で自動停止、録音中に閉じる警告。
- 分割: 手動 / 自動(時:分:秒、00:00:00=無効) / 24h強制 / 無音検出(既定OFF)。
- 保存先既定 `ドキュメント\LokuOn\Rec` + 日付フォルダ(録音開始日)。ファイル名テンプレート変数 `{Date}{Time}{yyyy}…{ss}{No}{Track}{Start}{End}{Length}{Device}{Preset}{ext}`、標準「日時形式」「トラック形式」、同名は(2)(3)、禁止文字は全角化。
- タグ(日本語OK、既定空、トラック番号タグ既定OFF)。プリセット=`Presets\名前.json`自動保存(保存先・番号は含めない)。
- 画面: 1280px以内・1画面、低頻度設定は折りたたみ、右上⚙(画面の色 自動/ライト/ダーク、スリープ防止、最小化動作、ヘルプ、バージョン、GitHub)、エラーは赤文字(確認は「はい/いいえ」ダイアログのまま)。
- 多重起動: 同じフォルダのexeだけ警告(2つ目は設定を保存せず終了)。
- ファイル一覧+プレイヤー(0.5〜2倍・音程維持、ごみ箱、名前変更、複数選択)。オプション(既定OFF、自動再開のみON): トレイ、ホットキー、予約録音、無音で自動開始/分割。ASIO(機材次第)。
- 保留/対象外: ニューモーフィズム風スキン(保留)、波形クリックシーク、トリミング、英語UI。

## 3. 構成
- `src/LokuOn.Core`(net8.0, OS非依存): Models(Preset/SourceSetting/AudioFormat), AppSettings(+SettingsStore, TemplateLibrary, BackdropRules), PresetStore(Presets\*.json), EncoderSession(FFmpeg引数), RecorderEngine/SourceBuffer/Resampler/Journal(復旧), NameTemplate, TimeText, WsolaStretcher, IniFile ほか。
- `src/LokuOn.Audio`(net8.0-windows): DeviceCatalog, CaptureSource, RecorderController(入力の開閉・出力スロット・録音/モニター), OutputDevice(WASAPI出力), FilePlayer。
- `src/LokuOn.App`(net9.0-windows, WPF): MainWindow.xaml + .xaml.cs/.Settings.cs/.Files.cs/.Tray.cs, AppInfoWindow(⚙), ThemeHelper, WindowEffects(Mica/Acrylic), PromptWindow, Controls/。
- 追加機能のCore(`src/LokuOn.Core`): Routing.cs(MixBus), OutputRenderer.cs, SourceBuffer.cs(タップ), Resampler.cs(Trim), Effects.cs(EffectSetting/EffectChain/EqBands/ParamBand/EqMath/ノイズゲート), OutputFx.cs(OutputFxSetting/Limiter/OutputFxChain), SourceReuse.cs(入力の引き継ぎ判定), Waveform.cs。App側: OutputWindow.cs, OutputFxWindow.cs, EffectWindow.cs, MainWindow.Output.cs, MainWindow.Fx.cs, Controls/GraphicEqControl.cs, Controls/LevelMeter.cs。
- `tests/LokuOn.SelfTest`: コンソール自己テスト(現在315件)。ffmpegで実エンコードまで検証。
- `.github/workflows/build.yml`: windows-latest。FFmpeg取得(n8.1 LGPL→master LGPL→gyan。再試行つき)＋6形式の実エンコード確認、自己テスト、単一exe publish、`publish/LokuOn/`を Artifact `LokuOn-win-x64` に。`v*`タグでRelease。

## 4. 作業のやり方（トークン節約）
- 最初から全ファイルを読まない。**変更に関係するファイルだけ grep/Read の部分読み**。MainWindow.Settings.cs(約900行)は特に範囲指定で読む。
- Core変更は Linux で検証可: `apt install dotnet-sdk-8.0` → `cd tests/LokuOn.SelfTest && dotnet restore --configfile <空のnuget.config> && dotnet run --no-restore`（nuget.orgはプロキシで遮断、restoreは空ソース設定で）。**App(WPF)はLinuxでビルド不可** → push して Actions の結果(`gh run list` / `gh run view --log-failed`)で確認。
- 1回のpushにまとめて変更し、ビルドの待ち回数を減らす。ビルド成功まで約3分。

## 5. 既知の注意点・過去の落とし穴
- Fluent テーマの GridView は表示されない → ファイル一覧は ListView+ItemTemplate+手作りヘッダ。
- ダーク+背景効果なしで真っ白になる件 → WindowEffects.Apply で不透明背景を明示。ライトでは背景効果は「なし」固定(BackdropRules.Effective)。
- UniquePath は自分自身のパスを除外して判定(「(2)」誤付与の修正済み)。
- SettingsStore.Load は ini の `[Preset:名前]` を Presets\*.json に移行してから LoadPresets する順序が重要。
- Preset.SaveFolder は `[JsonIgnore]`、ini は [Current] にだけ書く。プリセット適用時は保存先欄を上書きしない。
- 旧設定 AutoSplitMinutes は読み込み時に秒へ換算。ディスク閾値の旧既定(5/0.5)は新既定(1/0.1)に自動更新。

## 6. 未解決・次の候補
1. 実機チェック待ち: 4台目デバイス、Ogg録音、時:分:秒入力、プリセット保存/共有、折りたたみ表示、赤文字エラー、⚙のスリープ防止。
2. 【11/27 修正済み・実機未確認】「録音時間とファイル長が1秒ずれる」件: 録音中の経過表示(Hms)だけ切り捨てで、一覧・{Length}・ファイル名は四捨五入だったため。経過表示も四捨五入(TimeText.ToWholeSeconds)に統一。
3. 【11/27 結論=対応不要】Oggの圧縮率: libvorbis に圧縮率(compression_level)の設定が無いための仕様。音質はビットレートで決まり、Ogg では圧縮率欄が無効(ツールチップに記載済み)。
4. 詳細仕様(旧PROJECT.md)は失われているため、この文書と簡潔版が正。差異があればユーザーに確認。
5. ニューモーフィズム風ダークスキン(保留)。ASIO実機確認。
6. 【11/5 最適化・main反映済み】録音エンジンには触っていない。変更: ①Resampler: タップの重みを出力フレームごとに1回だけ計算(旧実装とビット一致を確認、約25%速い) ②LevelMeter: 文字(ラベル・目盛り)を使い回す ③最小化中/トレイ格納中はメーター・波形の描画を省く(ReadLevelsは常に実行) ④ファイル一覧に .ogg を追加(従来は録音しても再読込で消えていた) ⑤一覧の再読み込みで二重のファイル調べを廃止、保存先欄を離れたとき「保存先が変わった場合だけ」再読み込み ⑥build.yml: ZIPはタグ時のみ作成。11/7からビルド成功後に古いArtifactを自動削除して直近2件だけ残す(`LokuOn-win-x64`のみ対象、失敗してもビルドは成功扱い、`actions: write`権限)。WPF側(②③④⑤)はActionsでコンパイル成功を確認済み。**実機での確認は未**: メーター表示・最小化→復帰・Ogg録音後の一覧。
7. 軽量化の見送り案: WinForms(トレイ用NotifyIcon)をやめるとexeが小さくなる見込み(減る量は未計測)だが、Win32直叩きになり実機確認が必須。配布物の大半は ffmpeg.exe で、配布済みビルドをそのまま使う限り縮められない。
8. 【計画・未実装】出力・ルーティング・エフェクト機能(11/7決定)。詳細は `docs/SPEC-output-routing.txt`。決定事項: ①録音がメイン、出力は追加機能で別ウィンドウ(⚙の左のアイコン)。録音・出力は独立したスイッチで、出力側の障害で録音を止めない ②入力ごとに「録音に反映」「出力に反映」を別々に選択(初期値=出力のみ) ③送れるのは再生デバイスのみ(ステレオミキサー等の録音デバイスには不可)。取り込み元と同じデバイスは出力先に選べない(ループ防止) ④エフェクト(EQ→エコー→リバーブ)は入力ごと。メーターのダブルクリック/FXボタン/右クリックで小パネルを開く。入力切替・設定コピー・バイパスを付ける。出力ごとのエフェクトとVSTは後 ⑤出力・エフェクト・行列をプリセットに含める(旧プリセットは読み込み互換) ⑥段階: 内部をルーティング対応に→出力1台+時計ズレ補正→複数出力と行列画面→エフェクト→出力ごとFX→VST調査。次の一歩は段階1。
   追記(11/7): 出力ウィンドウは「出力ごとのカード」に決定。出力は最初から複数(最大4)。名前は自由に変更でき、既定は出力=ミックス1〜4、入力=入力1〜4(今のまま)。名前は1つを全画面で共有し、メイン画面に入力欄は増やさず既存の「入力1〜4」ラベルを置き換える。簡単モニターの既定はWindowsの既定の再生デバイス。詳細は仕様メモ。
   追記(11/7): カードは狭いとき折り返して2段目に並べる。入力一覧の折りたたみは手動のみで、出力ごとに記憶。行列表示は作らない。
   追記(11/7): 出力ウィンドウは全体にコンパクトにする(文字12px前後、余白10px前後)。決定事項の簡潔版は `docs/DECISIONS-summary.txt`。
   追記(11/7): カードは最初1枚(ミックス1)、「出力を追加」で最大4枚。削除は確認ダイアログ必須(既定=キャンセル)。新規カードの出力先は未選択で停止。カード枚数もプリセットに保存。
   【段階1 完了(11/7)】`src/LokuOn.Core/Routing.cs` に `MixBus`(入力を送りのオンオフ/音量に従って足し、全体音量→±1に切り詰め。録音のミックスと将来の出力ごとのミックスで共用)を追加。`RecorderEngine` の録音ミックス(従来のインライン計算)を `RecordingBus` 経由に置き換え。従来の計算とビット一致(108通り)をテストで確認。`engine.RecordingBus.SetSend(i,on,gain)` で入力ごとに録音への送りを切り替えられる(画面には未接続・既定は全部送る)。自己テスト165件成功(Linux、ffmpeg実録音を含む)。画面・設定ファイル(プリセット)は未変更(プリセットへの保存は段階3)。**実機未確認**: 録音が従来どおり動くこと(自己テストと同等だがWindowsの実デバイスでは未試験)。次は段階2(出力デバイス1つ+時計ズレ補正)。
   なお 11/7 から `docs/`・`*.md`・`*.txt` だけの変更ではビルドしない(build.yml の paths-ignore)。
   【段階2 実装(11/8)】出力デバイス1台。Core: `OutputRenderer`(再生デバイスのコールバックで駆動、入力ごとにTapから取り出し→`StreamResampler`(Trim付き)でデバイスのレート/チャンネルに変換→`MixBus`→±1。たまり目標50ms、P+I制御で変換比を±0.5%内で微調整、不足は無音で再たまり待ち、250ms超は捨てる)。`SourceBuffer.Tap`(null=従来どおり、録音エンジンとは独立)。Audio: `OutputDevice`(NAudio WasapiOut 共有・イベント駆動・60ms)、`DeviceCatalog.EnumerateOutputs/IsLoopCombination`(ループ防止)、`RecorderController.SetOutput/AttachOutput/PollOutput`(OpenSources/CloseSources に連動、出力側の失敗は録音に影響せず5秒ごと再試行)。画面: 設定タブ内の仮の展開欄「出力(試験機能・段階2)」(出力先・出力する・音量)。設定は [App] OutputDeviceId/OutputVolumeDb(オン/オフは保存しない)。Linux自己テスト246件成功(ずれ±500ppm〜±0.3%の60秒/5分シミュレーション、44.1k↔48k、停止/再開、チャンネル変換、クリップ)。
   **実機未確認**: WASAPI出力の実際の音・遅延(約110ms想定)、VB-CABLE宛、入力デバイスと同じ再生デバイスを選んだときの拒否、デバイスを抜いたとき録音が続くこと、録音開始/終了時に出力が再接続されること、画面の仮UI。次は段階3(複数出力・カード画面・プリセット保存)。
   【段階2 実機確認(11/8)】CABLE Input 宛で、PC内部音がCABLE Output経由でフリーソフトに録音できた。音量ピーク表示・途切れなしを確認済み。入力と同じ再生デバイスの選択は拒否される(確認済み)。未確認: デバイスを抜いたときの録音継続、出力中の録音開始/終了での再接続。落とし穴: NAudioの SampleToWaveProvider は byte[] を float[] として渡すので、そこへ Array.Copy/Clear すると ArrayTypeMismatchException(1サンプルずつ書く)。画面の「[診断]」行(呼出回数・たまり・エラー)は残してある。
   【段階3 実装(11/8)】複数出力(最大4)と出力ウィンドウ。Core: `SourceBuffer` が複数のタップ(AddTap/RemoveTap、出力カードごとに1つ)、`OutputRenderer(sources, taps, rate, ch)`、`Preset.Outputs`(OutputSetting: 名前/出力先/全体音量/入力ごとの送り(オンオフ・dB)/畳み)と `Preset.InputNames`(最大12文字、空=既定)を ini・JSONに保存(旧プリセットは出力1枚「ミックス1」で読める)。Audio: `RecorderController` は出力カードごとの管理(StartOutput/StopOutput/ForgetOutput/StopAllOutputs/ApplyOutputLive/CheckLoop、OpenSources/CloseSourcesに連動、外れたら5秒ごと再試行)。画面: ⚙の左の🔊ボタン→`OutputWindow`(コード生成のカード、幅340で折り返し、コンパクト。名前編集・出力先・出力する・全体音量・メーター・入力ごとの送りと音量・畳み・削除は確認ダイアログ既定=いいえ・「＋出力を追加」最大4)。出力中はボタンが「🔊 出力中」(緑)になりトレイ文言にも付く。入力名はメイン画面の入力ラベル/ゲインのラベル/メーター/カードで共通、ダブルクリックか右クリックで変更。プリセット切替時は動作中の出力を止める。段階2の仮の展開欄は撤去(診断はカードの状態表示のツールチップ)。ビルド成功。
   **実機未確認(段階3)**: 出力ウィンドウの見た目と操作全般、2枚以上の同時出力、ループになる出力先の拒否表示、カード削除、プリセット保存/切替で出力設定が復元されること、入力名の変更(メイン画面でのダブルクリック/右クリック)、トレイ表示。未実装: 簡単モニター(メイン画面のスイッチ)、入力ごとの「録音に反映」(エフェクト段階で実装)、出力ウィンドウの位置・大きさの記憶。次は段階4(入力ごとのエフェクト: EQ→エコー→リバーブ)。
   【段階3 実機確認(11/8)】出力ウィンドウ・カード・プリセット保存・入力名変更は問題なし。Bluetoothヘッドホンは、デバイスのMixFormatそのままで開く(16/24/32bit整数対応)ことで出力できた(float固定だと 0x80070057)。🔊ボタンは出力ごとのオン/オフ・すべて停止/再開・出力ウィンドウを開くメニュー。出力ウィンドウは読み込み中表示+一覧キャッシュ。
   【段階4 実装(11/8)】入力ごとのエフェクト。Core: `Effects.cs`(EffectSetting=EQ(ローカット/低域シェルフ/中域ピーク/高域シェルフ)+エコー+リバーブ(Freeverb)、反映先 ToRecording(既定false=録音は素の音)/ToOutput(既定true)、Bypass。EffectChain=RBJ BiQuad+遅延+Freeverb。何もかけない設定は配列に触れない)。`Preset.Effects[4]`(ini: Fx{n}…は初期値のままなら書かない、JSONはそのまま、旧プリセットは「かけない」)。`RecorderEngine.SetEffects`(録音に反映する入力だけ、入力ゲインのあとにかける。無音判定・自動開始はかける前の音=DryPeak)、`OutputRenderer.SetEffects`(出力に反映する入力だけ、入力ゲイン後・ミックス前。出力ごとに別インスタンス)、`RecorderController.SetEffects`(録音・出力へ即時反映)。画面: 各入力のゲイン行にFXボタン(かかっている=緑太字/バイパス=薄い)、メーターのダブルクリックでエフェクトパネル、右クリック/FX右クリックでメニュー(開く/バイパス/名前変更)。`EffectWindow`(入力切替・コピー/貼り付け・すべてバイパス・各スライダー(ダブルクリックで初期値)・録音/出力への反映・初期値に戻す)。自己テスト246件(EQ特性、エコー遅延、リバーブ減衰・発散なし、バイパスはビット一致、保存・旧プリセット、出力反映)。ビルド成功。
   **実機未確認(段階4)**: エフェクトの実際の音(EQ/エコー/リバーブ)、パネルの見た目・操作、FXボタンと右クリック、メーターのダブルクリック、録音に反映した音の確認、無音分割が素の音で働くこと、出力への反映、プリセット保存/切替で復元、CPU負荷(4入力すべてにリバーブ等)。次は段階5(出力ごとのエフェクト: 最終ミックスのEQ・リミッター)。VST(段階6)は調査のみ。
   【段階4 修正(11/8)】イコライザを3バンドのパラメトリックから、**10バンドのグラフィックEQ**(31/62/125/250/500/1k/2k/4k/8k/16kHz、各±12dB、オクターブ幅のピーキングBiQuad Q=1.41)に変更。`EffectSetting.Bands[10]`(iniは `Fx{n}EqBands`)。旧項目(HpfHz/LowDb等)は廃止。`EqBands`(周波数・名前・初期設定一覧)/`EqMath`(係数と特性計算)。画面: `Controls/GraphicEqControl`(自前描画: 縦のつまみ・実際の周波数特性のカーブ・ドラッグ/ダブルクリックで0dB/ホイール0.5dB)+初期設定の選択+リセット。ビルド成功。実機未確認(見た目・操作)。

【11/8追記】イコライザにローカット(20〜400Hz、12dB/oct、0=オフ)を追加(テスト253件)。波形表示の仕様は docs/SPEC-waveform.txt にまとめた。
【11/9】パラメトリックEQ(4バンド: 周波数20Hz〜20kHz・±12dB・Q0.3〜8)を追加。グラフィックEQと同時に使え、順番は ローカット→グラフィック→パラメトリック→エコー→リバーブ。エフェクト画面はイコライザを「グラフィック/パラメトリック」のタブにして余白を詰めた(ローカットは独立した行)。テスト266件。実機未確認: 画面の見た目・タブの操作感。
【11/9 続き】エフェクト画面を再編成: 文字を12.5pxに拡大、上タブ「イコライザ」(上から グラフィック→ローカット→パラメトリック。グラフは常に表示で、ローカット・パラメトリックの変化も同じ曲線に出る。グラフィックがオフのときは曲線から帯域分を除きつまみだけ薄くする)と「エコー・リバーブ」。幅620。実機未確認: 見た目・高さが画面に収まるか。
【11/9 続き2】エフェクト画面のタブ見出しに、かかっているものの内訳を表示(例: イコライザ ● グラフィック・ローカット / バイパス中は ○)。
【11/9 段階5 実装】出力ごとのエフェクト。各出力カードのヘッダに「FX」ボタン(かかっていると「FX ●」、バイパス中は「FX ○」)→専用ウィンドウ(OutputFxWindow): グラフィックEQ(曲線は常に表示)→ローカット→パラメトリックEQ→リミッター(上限-24〜0dB・戻り20〜1000ms)。かける位置は「全体音量のあと・切り詰め(±1)の前」(MixBus.Process の post フック。リミッターが効く前にハードクリップされないようにするため)。リミッターは1.5ms先読み式で、上限を超えないことを数式どおり保証(必要ゲインの最小値フィルタ+移動平均)、左右連動、遅延はその出力だけ1.5ms。何もかけない/バイパスは配列に触れない(ビット一致)。設定は OutputSetting.Fx(ini: Output{n}Fx*、JSON、旧プリセットは「かけない」で読める)。コード: Core/OutputFx.cs(OutputFxSetting / Limiter / OutputFxChain)、OutputRenderer.SetMasterFx、RecorderController.ApplySends、App/OutputFxWindow.cs。テスト284件(出力FX18件: 上限保証・左右連動・遅延・戻り・ビット一致・EQ/ローカット/パラメトリック・全体音量+12dBでの動作・保存復元・旧プリセット)。実機未確認: FXボタンと専用ウィンドウの見た目・操作、実際の音(特にリミッターの聞こえ方)、出力中に設定を動かしたときの音切れ、CPU。次は段階6(VST調査のみ)。
【11/9 ノイズゲート・出力ボタン】入力ごとのエフェクトに「ノイズゲート」を追加(かける順は ゲート→ローカット/EQ→エコー→リバーブ)。しきい値-70〜-10dB(既定-45)、戻り20〜1000ms(既定200)、下げる量6〜80dB(既定40)。左右連動、開く3ms、閉じる閾値は開く閾値の4dB下+60ms保持でバタつき防止。録音の無音分割・自動開始はゲート前の音(DryPeak)で判定するので影響なし。エフェクト画面は「イコライザ / ノイズゲート / エコー・リバーブ」の3タブ。ini: Fx{n}Gate*。メイン画面の🔊ボタン: クリック=メニュー(0.3秒待ってから出す)、ダブルクリック=出力ウィンドウ。テスト297件。実機未確認: ゲートの聞こえ方(語尾の切れ・ノイズの残り)、🔊ダブルクリックの感触。
【11/9 段階6(調査のみ)】docs/INVESTIGATION-vst.txt にまとめた。結論: VST3 SDKはMIT(3.8〜)で問題なし。アプリ内で直接読み込むとプラグインの落ち方次第で録音ごと落ちるので、別プロセスのヘルパーexe+共有メモリ方式を推奨。ヘルパー側で NAudio.Vst3 3.3.0 を使えば本体のNAudio 2.2.1のまま。実装は未着手(ユーザーの判断待ち: 使いたいプラグイン、録音側のみでよいか、6a試作に進むか)。
【11/9 まとめ・整理】追加機能以降の実装まとめを docs/SUMMARY-additions.txt に作成。簡単モニターは不要の可能性が高いため未実装(再検討候補。聞かれたときの答えは同ファイルの7章)。VSTは保留。実機確認の保留: 録音中の出力デバイス抜き、出力中の録音開始/終了での再接続。
【11/9 録音開始・終了での出力の途切れ(約0.5秒)を修正】従来は録音開始のたびに入力デバイスを閉じて開き直していたため、出力も一緒に途切れていた。変更: ①開いている入力が「枠・デバイス・サンプルレート・チャンネル数が同じ、かつすべて接続中」なら、開き直さずに引き継ぐ(判定は Core/SourceReuse.CanReuse)。引き継ぐときは入力ゲインをプリセットに合わせ、取り込み用バッファを Clear する(録音前の古い音を先頭に混ぜないため。出力用タップには触れない)。②録音終了時、モニターか出力が必要なら入力を閉じずに残し、画面側の StartMonitor が引き継ぐ(モニター状態だけ作り直す)。③条件が合わない/つながっていない入力がある場合は従来どおり開き直す。引き継いだときはログに「入力を開き直さず引き継ぎました(破棄した音 n ms)」と出る。通常のモニター再開(RestartMonitor)は従来どおり開き直す。テスト310件。実機未確認: 途切れの解消、録音先頭に古い音が混ざらないこと、引き継ぎ後のデバイス抜き差し。
【11/9】途切れ修正を実機確認(問題なし)。docs/SUMMARY-additions.txt を改訂(4b章を追加)。
【11/9 LokuOnX との比較・取り込み】別アプローチの自作リポジトリ ghghuser/LokuOnX(M9まで。出力・エフェクトは無し)と比較。LokuOn に既にあるもの(サイズ目安・予約・復旧・ホットキー・プリセット等)は同等以上なので触れず、足りない所だけ取り入れた。①テーマに「ニューモーフィズム・ダーク」(`softdark`)を追加(Themes/SoftDark.xaml: ボタン=光と影の2枚重ね、入力欄=へこみ風。背景は不透明 #282B31 固定で Mica/アクリルは使わない。ThemeHelper.IsSoft/SolidBack、WindowEffects.Apply の soft 引数。ほかのテーマ・部品はFluentのまま)。②録音ファイル一覧に絞り込み欄(ファイル名と日付フォルダ名、ICollectionView のフィルター。件数は「表示 / 全体」)。③PcmConverter の16/32bit変換を MemoryMarshal.Cast で一括化(結果はビット一致、テストPcmTests追加。自己テスト314件)。**実機未確認**: ニューモーフィズム・ダークの見た目(ボタンのサイズ感・文字の読みやすさ・コンボやタブなどFluent部品との相性)、絞り込み欄。未取り入れ(要相談): 大きな時計・全体波形・ゲインとメーターの融合・インジケーター(常時)などレイアウトの作り替え。
【11/9 LokuOnX から有用な部分を融合(レイアウト・配色は変えず)】①ファイル名・日付フォルダ名の入力欄の右に「？」ボタン → `VariableEditorWindow`(変数の説明一覧、押すとカーソル位置に入るボタン、結果のプレビュー。変数の定義は App/VariableHelp.cs)。②ホットキー欄は `HotkeyCapture`(欄をクリックしてキーを押すと「Ctrl+Alt+F9」の形で入る。Delete/BackSpaceで空。IME無効)。③説明の無かった欄にツールチップ(保存先・日付フォルダ・テンプレート・無音分割・音で開始/停止・デバイス切断・入力確認・一時停止・分割)。コードは App/MainWindow.Help.cs。見送り: 履歴/フォルダのタブ(保存先の自動読み込みで足りるため)、インジケーター(常時)=LokuOn の「入力確認」と同じ機能。**実機未確認**: 「？」ウィンドウの見た目と操作、ホットキー欄でのキー入力(Win キー・テンキー・IME)、ツールチップの文面。
【11/9 一時停止ホットキー・FFmpeg取得の見直し】①グローバルホットキーに「一時停止/再開」を追加(既定 Ctrl+Alt+F11、ini: HotkeyPause、録音中のみ有効=ボタンと同条件)。②build.yml の FFmpeg 取得を LokuOnX と比べて見直し: 候補を「n8.1安定版LGPL → master LGPL → gyan GPL(最後の手段・警告表示)」に、同じURLの再試行(最大3回、404など4xxは再試行せず次の候補へ)、エンコーダー検査は「音声(A)のエンコーダー行だけに一致する正規表現」(従来の部分一致は説明文の同じ文字にも反応し得た)+ 6形式(mp3/m4a/flac/ogg/opus/wav)を実際に0.2秒ぶんエンコードして確認、に変更。自己テストは従来どおり continue-on-error(失敗してもビルドは止めない)。
【11/18 SonarQube Cloud】`.github/workflows/sonar.yml` を追加(build.yml とは別。push(main)とPRで解析、プロジェクトキー ghghuser_LokuOn / 組織 ghghuser)。.sln が無いので dotnet build は App と SelfTest のcsprojを指定。**SONAR_TOKEN がリポジトリのSecretsに無いと解析を飛ばして警告のみ**。SonarCloud側の「Automatic Analysis」が有効だとCI解析と衝突するのでオフにする。Greptile連携済み。CodeRabbitはPRを作ったときに動く(mainへの直接pushでは動かない)。

