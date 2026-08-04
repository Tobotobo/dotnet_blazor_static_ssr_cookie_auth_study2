# dotnet_blazor_static_ssr_cookie_auth_study2

## 概要

* 注意！まだ試行錯誤中！
* .NET Blazor の Static SSR でシンプルな Cookie 認証を実装する
* [dotnet_blazor_static_ssr_cookie_auth_study1](https://github.com/Tobotobo/dotnet_blazor_static_ssr_cookie_auth_study1) を改造中...
* ログインを必須にし、未ログインの場合は中央にログインフォームがあるログインページを表示
* --auth Individual で作成した構成に寄せていく

## 詳細

```bash
dotnet new blazor --interactivity None --no-https false -n DotnetStudy 
```

```bash
dotnet run --project DotnetStudy
```

## TODO

* `/Account/LoginEx` を直す
* サイドバーなどが無いレイアウトの追加
* Login ページを標準に寄せる
* `DotnetStudy\Security\DemoUserStore.cs` をちゃんとする
* Fluent UI Blazor 版を作る
* サイドバーではないメニュー構成
* ビジネスロジックの分離
* 外部認証サービスへの変更