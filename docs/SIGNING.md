# 代码签名（消除「无法验证的发行者」提示）

## 问题

AudioSidecar 目前**未签名**，所以 Windows SmartScreen 会在每次启动时提示「Windows 已保护你的电脑 / 未知发布者」，需要手动点「更多信息 → 仍要运行」。

彻底消除这个提示的唯一办法是**给 exe 做代码签名**。普通个人自签证书无效（会被系统拒绝），必须使用**受信任 CA 签发**的证书。

## 推荐方案：SignPath Foundation（开源项目免费）

[SignPath Foundation](https://signpath.org) 为开源项目提供**免费代码签名**。本项目是 MIT 开源项目，符合条件。

### 一、申请与配置（一次性，需要你在 SignPath 网站上操作）

1. 打开 <https://app.signpath.io> 注册账号（可以用 GitHub 账号登录）。
2. 创建一个 **Organization**（组织），提交后等待 SignPath 审核通过（他们主要确认是真实开源项目）。
3. 在组织下创建一个 **Project**（项目），填写仓库信息。
4. 为该 Project 申请一张**签名证书**，并创建一个 **Signing Policy（签名策略）**。
5. 创建一个 **Artifact Configuration（制品配置）**，用来描述要签名的文件。
6. 创建一个 **CI User（CI 用户）**，并为其分配该 Project 的角色，生成 **API Token**。
7. 在仓库里安装 **SignPath GitHub App**：<https://github.com/apps/signpath>（给本仓库授权）。

> 记下这些值，下面要用：
> - `Organization ID`（UUID）
> - `Project Slug`
> - `Signing Policy Slug`
> - `Artifact Configuration Slug`
> - `API Token`

### 二、把密钥存成 GitHub Secrets

在仓库 **Settings → Secrets and variables → Actions → New repository secret** 添加：

| Secret 名 | 值 |
|---|---|
| `SIGNPATH_ORGANIZATION_ID` | Organization UUID |
| `SIGNPATH_PROJECT_SLUG` | Project Slug |
| `SIGNPATH_SIGNING_POLICY_SLUG` | Signing Policy Slug |
| `SIGNPATH_ARTIFACT_CONFIGURATION_SLUG` | Artifact Configuration Slug |
| `SIGNPATH_API_TOKEN` | CI User 的 API Token |

### 三、在工作流里接入签名

签名需要「先构建 → 上传未签名产物 → 提交签名 → 等待 → 下载已签名产物 → 发布」。下面是一个可用的流程骨架（以 SignPath 官方文档为准：<https://about.signpath.io/documentation/github>）：

```yaml
- name: Build
  shell: pwsh
  run: powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1

- name: Upload unsigned artifact
  uses: actions/upload-artifact@v4
  with:
    name: sidecar-unsigned
    path: dist/AudioSidecar.exe

- name: Submit signing request
  id: sign
  uses: signpath/github-action-submit-signing-request@v1
  with:
    api-token: "${{ secrets.SIGNPATH_API_TOKEN }}"
    organization-id: "${{ secrets.SIGNPATH_ORGANIZATION_ID }}"
    project-slug: "${{ secrets.SIGNPATH_PROJECT_SLUG }}"
    signing-policy-slug: "${{ secrets.SIGNPATH_SIGNING_POLICY_SLUG }}"
    github-artifact-id: "${{ steps.upload.outputs.artifact-id }}"
    artifact-configuration-slug: "${{ secrets.SIGNPATH_ARTIFACT_CONFIGURATION_SLUG }}"
    wait-for-completion: true

- name: Download signed artifact
  uses: signpath/github-action-download-signed-artifact@v1
  with:
    api-token: "${{ secrets.SIGNPATH_API_TOKEN }}"
    organization-id: "${{ secrets.SIGNPATH_ORGANIZATION_ID }}"
    project-slug: "${{ secrets.SIGNPATH_PROJECT_SLUG }}"
    signed-artifact-id: "${{ steps.sign.outputs.signed-artifact-id }}"
    output-artifact-directory: dist-signed

- name: Create Release
  uses: softprops/action-gh-release@v2
  with:
    files: dist-signed/*
    generate_release_notes: true
```

> 具体 input 名称以 SignPath 官方文档为准，接入时以文档里的示例为准微调。

### 四、仓库侧的落地方式

为避免签名没配好时把发布流程弄坏，当前 [release.yml](../.github/workflows/release.yml) 仍按**未签名**方式发布。等你在 SignPath 配好、把 Secrets 填好后，我再把上面的签名流程并进发布工作流（或新建 `release-signed.yml`），随后每次发布就会自动签名。

## 备选方案

- **购买 OV 代码签名证书**：约每年 $200+，且 2023 年起 CA/B 论坛要求证书私钥存放在硬件令牌/云 HSM 中，流程较繁琐。
- **暂不签名**：README 已写明「更多信息 → 仍要运行」；同时可在 Release 页面附 SHA256 校验值供用户核对文件未被篡改。
