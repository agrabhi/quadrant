# Publishing Quadrant to the Microsoft Store

## One-time setup

1. **Developer account.** Go to https://storedeveloper.microsoft.com, choose **Get started for free**, then **Individual developer**. Sign in with a personal Microsoft account and complete the ID check.
2. **Reserve the name.** Done: the reserved Store name is **Quadrant Window Manager** (plain "Quadrant" was taken). It must match `DisplayName` in `packaging/AppxManifest.xml` exactly. The publisher display name is **Tambark Creek Solutions**.
3. **Product identity.** In the app's **Product identity** page, copy these three values into `packaging/store-identity.json`:
   - `Package/Identity/Name` → `IdentityName`
   - `Package/Identity/Publisher` → `Publisher`
   - `Package/Properties/PublisherDisplayName` → `PublisherDisplayName`

   Commit and push. The next GitHub build produces an uploadable package.

## Test the Store package before submitting

1. Turn on **Developer Mode**: Settings → System → For developers.
2. Download the **Quadrant-MicrosoftStore** artifact from the latest GitHub build and unzip it.
3. In PowerShell, from this repo's folder:
   ```powershell
   .\packaging\test-install.ps1 -Bundle "$HOME\Downloads\Quadrant_0.1.8.0.msixbundle"
   ```
   (Use the real file name.) If PowerShell refuses to run scripts, first run
   `Set-ExecutionPolicy -Scope Process Bypass`.
4. Start **Quadrant Window Manager** from the Start menu and check it.
5. Remove the test install with `.\packaging\test-install.ps1 -Uninstall` before installing from the Store.

## Each release

1. Open the latest successful **Build** run on the GitHub **Actions** tab and download the **Quadrant-MicrosoftStore** artifact. It contains a `.msixbundle` file.
2. In Partner Center, start a new submission and fill in the sections below. You only have to type most of them the first time.
3. Click **Submit for certification**. Microsoft reviews the app, usually within a few days.

## Beta

The app currently shows **Beta** in its tray tooltip, About box and file properties (`<ReleaseChannel>` in `Quadrant.csproj`). Store package versions can't carry a "beta" label, so say it in the listing instead: start the description with "Beta:", or submit to a private audience or as a package flight first. When the app leaves beta, empty `<ReleaseChannel>` and change the version prefix in `.github/workflows/build.yml` to `1.0.`.

## Submission answers

**Pricing and availability:** Free, all markets (or choose).

**Properties**
- Category: **Productivity** (subcategory: none)
- "Does this product access, collect, or transmit personal information?" **No.** Because the answer is No, a privacy policy URL is optional. See `PRIVACY.md` if you want to publish one.
- Product declarations: leave the defaults.

**Age ratings:** complete the questionnaire. Quadrant has no user content, chat, purchases or online features, so every answer is No.

**Packages:** upload the `.msixbundle`. Partner Center will ask why the app needs the **runFullTrust** capability. Suggested answer:

> Quadrant is a classic Win32 (.NET WinForms) desktop app. It needs full trust to register global keyboard shortcuts and to move and resize other applications' windows, which is its core function.

**Store listing (English):**

- **Description:**
  > Quadrant is a Magnet-style window manager for Windows. If you use Magnet on your Mac and miss it on your PC, Quadrant gives you the same way of working.
  >
  > Quadrant keeps your desktop organized. Snap any window into halves, quarters, thirds or two-thirds of the screen with a keyboard shortcut, or by dragging it to an edge or corner. A preview shows where it will land.
  >
  > • Keyboard shortcuts for every layout (Ctrl+Alt+arrows, and more), all customizable
  > • Drag to an edge for halves, a corner for quarters, the top to maximize, or the bottom for thirds
  > • Repeat Ctrl+Alt+← / → to move a window across monitors
  > • Works with multiple monitors and mixed display scaling
  > • Lives quietly in the system tray, with optional start with Windows
  >
  > Private by design: Quadrant never connects to the internet. No accounts, no ads, no tracking, no AI.
  >
  > Inspired by Magnet, the window manager for macOS (magnet.crowdcafe.com). Quadrant is an independent app and is not affiliated with or endorsed by Magnet or its developers.
- **Short description:** A Magnet-style window manager for Windows: snap windows into halves, quarters and thirds with shortcuts or by dragging. No tracking, no AI.
- **Features (one per line):** Keyboard window snapping · Drag-to-edge snapping with preview · Halves, quarters, thirds, two-thirds · Multi-monitor support · Customizable shortcuts · No data collection
- **Search terms:** window manager, snap windows, window tiling, split screen, keyboard shortcuts, multitasking, productivity. Don't use "Magnet" as a search term: using another product's name to draw search traffic can break Store policy.
- **Screenshots:** at least one, 1366×768 or larger. Suggested shots: the tray menu open, two windows snapped side by side, and the blue drag preview.
- **Store logo:** `packaging/listing/StoreLogo-300x300.png`.

## Notes
- Each upload must have a higher version than the previous one. GitHub builds use `0.1.<build number>.0`, so this happens automatically. To move to 1.0, change the `0.1.` prefix in `.github/workflows/build.yml`.
- The Store signs the package, so no code-signing certificate is needed for Store users.
- Store installs keep settings in `%LOCALAPPDATA%\Packages\<package family>\LocalState`, and use the Windows startup-task mechanism for "Start with Windows" (the user can also change it in Task Manager → Startup apps).

## Automatic publishing from GitHub

Pushing a version tag (`git tag v0.2.0` then `git push --tags`) makes the GitHub build upload the new package to Partner Center and submit it for certification. The listing text stays as it is in Partner Center. This needs a one-time setup:

1. **Partner Center → Account settings → Tenants**: choose **Create** to make a new Microsoft Entra ID tenant, or associate one you already have.
2. **Account settings → User management → Microsoft Entra applications → Create Microsoft Entra application.** Give it the **Manager** role. Then open it and click **Add new key**. Copy the **Client ID** and **Key** right away, because the key is shown only once.
3. Note your **Tenant ID** (on the same app page) and **Seller ID** (Account settings → Legal info → Developer → Seller ID).
4. **GitHub → this repository → Settings → Secrets and variables → Actions → New repository secret**. Add four secrets:
   - `PARTNER_CENTER_TENANT_ID`
   - `PARTNER_CENTER_SELLER_ID`
   - `PARTNER_CENTER_CLIENT_ID`
   - `PARTNER_CENTER_CLIENT_SECRET` (the key)

Until the secrets exist, tagged builds skip this step with a warning. If a draft submission is open in Partner Center, submit or delete it first, so the automatic one doesn't clash with it. The key expires (you choose 1 or 2 years); when it does, add a new key and update the secret.
