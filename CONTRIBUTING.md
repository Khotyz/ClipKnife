# Contributing to ClipKnife

Thanks for taking the time to contribute. This guide explains how to report problems, propose changes and build the project.

By participating you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Ways to contribute

- **Report a bug** with the [bug report form](https://github.com/Khotyz/ClipKnife/issues/new?template=bug_report.yml).
- **Suggest a feature** with the [feature request form](https://github.com/Khotyz/ClipKnife/issues/new?template=feature_request.yml).
- **Improve a translation.** ClipKnife ships in 8 languages.
- **Send a pull request** for a fix or an improvement.

For anything larger than a small fix, open an issue first so the approach can be agreed before you invest time.

## Building

Requirements: Windows with the .NET Framework 4.8 developer tools, or Mono on Linux for the core and tests.

```bat
build.bat
```

```sh
sh ./build.sh
```

The result is placed in `dist/`.

## Running the tests

```sh
bash tests/run.sh
python3 tests/studio_test.py
```

`tests/run.sh` builds and runs the core, manifest and command-line tests. `tests/studio_test.py` drives the caption studio in a headless browser and needs Playwright. Both must pass before a pull request is merged.

## Code guidelines

- C# 5 syntax only, and no NuGet packages. The app targets .NET Framework 4.8.
- Identifiers are in English.
- Every user-visible text lives in `src/Core/Strings.cs` (English and Portuguese) and `src/Core/Strings.Extra.cs` (the other languages). The studio's texts live in `src/Web/studio.js` and `src/Web/lang.js`. Never hard-code UI text.
- Every button, selector and slider needs a tooltip.
- Keep source files free of comments. Prefer clear names. A single short comment is acceptable only to explain *why* a named constant has its value.
- Do not log or send personal data.
- Keep changes focused. One pull request should do one thing.

## Pull requests

1. Fork the repository and create a branch from `main`.
2. Make your change and add or update tests.
3. Run the tests.
4. Open a pull request and fill in the template.

Use short, imperative commit messages, for example `Fix crop offset on odd widths`.

## Security issues

Do not report vulnerabilities in public. See the [Security Policy](SECURITY.md).

## License

By contributing you agree that your contributions are licensed under the [GNU General Public License v3.0](LICENSE).
