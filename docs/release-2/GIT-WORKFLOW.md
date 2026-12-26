# MTMS Release 2 — Git Workflow

## 1. Objective

Maintain a stable Release 1 baseline while developing Release 2 safely and systematically.

## 2. Main Branches

### main
- Contains stable, verified releases.
- Release 1 baseline is tagged `v1.0.1`.
- No direct feature development.
- Changes should arrive through reviewed pull requests.

### develop
- Main Release 2 integration branch.
- Receives completed feature branches.
- Must build and pass relevant tests before merging.

### feature/*
- Used for individual development tasks.
- Created from `develop`.
- Merged back into `develop` through pull requests.

Examples:
- `feature/api-foundation`
- `feature/jwt-authentication`
- `feature/stations-api`
- `feature/email-otp`
- `feature/google-oauth`

## 3. Branch Workflow

1. Switch to `develop`.
2. Pull the latest changes.
3. Create a feature branch.
4. Implement one focused task.
5. Build the solution.
6. Run relevant tests.
7. Commit successful changes.
8. Push the feature branch.
9. Open a pull request into `develop`.
10. Review and merge after verification.

Commands:

```powershell
git switch develop
git pull origin develop
git switch -c feature/api-foundation
```

## 4. Conventional Commits

Format:

`type(scope): short description`

Common types:

| Type | Purpose |
|---|---|
| feat | New feature |
| fix | Bug fix |
| refactor | Code restructuring |
| test | Tests |
| docs | Documentation |
| build | Build configuration |
| ci | CI/CD |
| chore | Maintenance |
| perf | Performance improvement |

Examples:

```text
feat(api): add station listing endpoint
fix(auth): reject expired refresh tokens
test(api): add station integration tests
docs(release-2): document API architecture
```

## 5. Commit Rules

- Commit small, logical changes.
- Build before committing.
- Run relevant tests before committing.
- Never commit passwords, API keys or secrets.
- Do not commit generated build output.
- Use meaningful commit messages.

## 6. Pull Request Rules

Every feature pull request should include:
- Related GitHub Issue.
- Summary of changes.
- Testing performed.
- Screenshots where relevant.
- Any known limitations.

Before merging:
- Verify the build.
- Verify relevant tests.
- Review changed files.
- Confirm no secrets are included.

## 7. Release Protection

- Keep `main` as the stable release branch.
- Preserve tag `v1.0.1`.
- Do not develop Release 2 directly on `main`.
- Merge `develop` into `main` only after Release 2 acceptance and final regression testing.

## 8. Release Tagging

Future release tags:

- `v1.0.1` — Release 1 Patch 1.
- `v2.0.0` — Release 2 final release.

## 9. Recovery Strategy

If a feature introduces problems:
- Stop further changes.
- Identify the last successful commit.
- Fix or revert the feature branch.
- Keep `main` untouched.
- Re-run the regression suite before merging.