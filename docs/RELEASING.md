# Publishing a release

## First upload

**With GitHub Desktop (easiest)**

1. Install [GitHub Desktop](https://desktop.github.com) and sign in.
2. Choose **File > Add local repository**, pick this folder, then choose **create a repository** when asked. Keep the existing README, license and .gitignore.
3. Commit, then click **Publish repository**. Untick **Keep this code private** if you want others to see it.

Commits show your name and email publicly. To hide your address, use the `noreply` address from GitHub's **Settings > Emails**.

## Make a release

1. For a new version, update the three version numbers in `src/AssemblyInfo.cs` and add notes to `CHANGELOG.md`.
2. Run the tests, then build the files:

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\test.ps1
   ```

   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1 -Package
   ```

3. Try `dist\HydraControl.exe` on a real Hydra 10.
4. Commit and push the changes.
5. On GitHub, open **Releases > Draft a new release**.
6. Create a tag such as `v1.0.0`. It must match the version number.
7. Paste the notes from `CHANGELOG.md`.
8. Attach the zip and `SHA256SUMS.txt` from `dist`, then publish.

**Or let GitHub build it:** push a tag such as `v1.0.0`. The Release workflow builds and tests the app and prepares a **draft** release for you to check and publish. If a release with that tag already has files, the workflow leaves it alone.
