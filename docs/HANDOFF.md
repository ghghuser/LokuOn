# LokuOn 引き継ぎ手順(新プロジェクト・新チャット用。2026-12-17 作成)

旧プロジェクトを削除しても困らないよう、必要な情報はすべてこのリポジトリ(ghghuser/LokuOn)の中にある。
プロジェクトの記憶・旧チャットは参照できない前提で書いてある。**新チャットは、まずここ→PROJECT.md の順に読む。**

## 1. 読む順番(トークン節約のため、必要な分だけ)
1. この docs/HANDOFF.md(手順と環境メモ)
2. PROJECT.md の「0-A 最重要ルール」「0-C 進行ログ」「0-D 開発方針」(0-C の末尾が最新)
3. docs/USER-DECISIONS.txt(ユーザーの決定事項・好みの原文。判断に迷ったときに見る。全部は読まなくてよい)
4. 必要になったときだけ: docs/SUMMARY-additions.txt(追加機能の実装まとめ)、docs/PLAN-localization.txt(多言語化の計画)、docs/COMPAT-LokuOnX.txt(LokuOnX との互換の対応表)、docs/PROPOSALS-for-LokuOnX.txt(LokuOnX への改善案。報告済み)、docs/LESSONS-new-app.txt(別アプリ向けの教訓。LokuOn の作業では不要)、docs/SPEC-*.txt・INVESTIGATION-vst.txt・DECISIONS-summary.txt

## 2. セッションの始め方(コマンド・手順の実績)
- リポジトリ取り込み: `mcp__claude-code-remote__add_repo`(owner=ghghuser, repo=LokuOn, access=push)。結果の指示どおり、clone の直前に `find . -maxdepth 1 -name '*:*'` を実行し、何も出なければ
  `git clone --depth 1 https://github.com/ghghuser/lokuon /home/claude/lokuon`(タイムアウトは長め=10分)。clone は1回だけ(並列にしない。429 のときは5秒待って1回だけ再試行)。
- register_repo_root ツールが無いセッションでは、PROJECT.md を直接読んで進めてよい(実績あり)。
- push: `git -c user.name="Claude" -c user.email="noreply@anthropic.com" commit ...` のあと `git -c push.negotiate=true push -q origin HEAD:main`。直接 main へ(PRは作らない。0-A)。コミット末尾の attribution 行は、そのセッションの system-reminder の指示に従う。
- ビルド確認: push のあと `gh run list --limit 2` で「Build LokuOn」「SonarQube」が success になるまで待つ(2〜3分)。成功を確認してから報告する。
- 比較用リポジトリ LokuOnX(読み取り専用): `add_repo`(owner=ghghuser, repo=LokuOnX, access=read)→ `GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 https://github.com/ghghuser/lokuonx /home/claude/ghghuser/lokuonx`。**LokuOnX には絶対に手を加えない**(ユーザー指示 2026-12-07)。気づいた点は docs に「改善案」として書き、報告する。
- Core の自己テスト(Linux): `apt-get update && apt-get install -y dotnet-sdk-8.0` のあと、空のNuGet設定(`<configuration><packageSources><clear/></packageSources></configuration>`)を作って
  `cd tests/LokuOn.SelfTest && dotnet restore --configfile <その設定> && dotnet run --no-restore -c Release`。ffmpeg が PATH に必要。最新=361件成功。WPF/Audio は Actions のビルドだけが確認手段。
- Sonar の Issues 確認: PROJECT.md 0-B の手順(sonar-issues.yml を dispatch して `gh run view <id> --log`)。
- **Codespaces は使わない**(0-A)。ローカル実行が必要なときは、初心者向けに1ステップずつ書く。

## 3. 作業のルール(要約。詳細は PROJECT.md 0-A / 0-D と docs/USER-DECISIONS.txt)
- 返答は日本語。最初の返信は「PROJECT.md の現在の状態・保留事項・未確認の項目」を短くまとめて、次に何をするかユーザーに聞く。
- 大きな作りは先に質問(AskUserQuestion。選択肢2〜4個、推奨を先頭)。小さな修正は直して push。自分から新機能を始めない。
- 実機で確認できていない部分は「未確認」と書く。実機確認の依頼は5項目以内の番号付き。ユーザーは番号付きで結果を返す。
- トークン節約: 作業をまとめる、ログは必要な部分だけ、長い説明をしない。
- 区切りごとに PROJECT.md の 0-C を1〜3行更新して push(中断しても、同じチャットを受け取って続きから進められるように)。同じ依頼を受け取ったら、まず 0-C で完了済みか確認し、やり直さない。
- 文言は体言止め(です・ます調にしない)。文言は Core/Lang/ja.ini と en.ini の両方にキーを足す(自己テストが全キーを検査)。
- 他リポジトリ(LokuOnX)は読み取りのみ。
- スクリプト・ツールを作るとき: 出力ファイル(ログ等)は1フォルダにまとめる、補助ファイルは番号接頭辞で親と関連づける、追加した起動用ファイルは接頭辞(例 0A_)で目立たせる(ユーザーの共通の好み)。

## 4. 現在の状態(2026-12-17 時点。最新は PROJECT.md 0-C)
- 計画済みの作業はすべて完了。ビルド成功・Sonar 0件・自己テスト361件成功。
- 直近(2026-12-07)に、LokuOnX 形式の Profiles\*.json を読む互換、保存先を Profiles\ に変更(旧 Presets\ は自動移行)、ツールチップ2件を追加し push 済み(ビルド成功)。
- **実機確認の報告がまだ(未確認)**: ①今までのプリセットが消えず一覧に出る(Presets→Profiles の移行) ②LokuOnX の `Profiles\*.json` を LokuOn の `Profiles` フォルダへコピーすると、プリセットに出て選べる ③「予約録音」「デバイス再取得」のツールチップ表示。
- 保留: VST対応(再開前に3点の判断が必要=SUMMARY-additions.txt)、録音中に出力デバイスを抜く挙動の確認(最後まで保留)、簡単モニター(不要の可能性)。
- 次の一歩: ユーザーの指示待ち。候補=上の実機確認の結果を聞く/最終確認(動作・セキュリティ・バグが出そうな箇所の点検)/VST/CI・文言の細かい調整。

## 5. 関連リポジトリ・サービス
- ghghuser/LokuOn(本体。非公開)。ghghuser/LokuOnX(別アプローチの姉妹アプリ。公開。読み取りのみ)。
- SonarQube Cloud(キー ghghuser_LokuOn、組織 ghghuser。Secrets の SONAR_TOKEN)、Greptile 連携済み、CodeRabbit は GitHub 連携済み(PRを作ったときだけ動く)。

## 6. このファイルの更新
手順や環境が変わったら、このファイルを直す。状態の更新は PROJECT.md の 0-C に書く(ここの「4. 現在の状態」は節目でだけ更新)。
