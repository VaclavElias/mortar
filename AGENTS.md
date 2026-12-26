# Repository instructions

The full guidance is [.github/copilot-instructions.md](.github/copilot-instructions.md); read it before making changes. The rules below are the ones most often broken.

## Leave work uncommitted

- Never commit, push or open a pull request. The maintainer reviews every file and commits what is approved.

## Line endings and end of file

- Use CRLF line endings, as `.editorconfig` defines.
- Files end on their last character, with no final newline and no trailing empty line. A tool that appends one must be followed by trimming it.
- Before handoff, check every touched file with `git ls-files --eol <path>` (it should read `w/crlf`) and check its last bytes.
- Do not create line-ending-only diffs.

## Notes and work queue

- Read [notes/now.md](notes/now.md) and what it links for the work in hand before starting substantive work. The user's current request takes precedence over the queue.
- After work that changes implementation, behaviour, architecture or a decision, update `notes/now.md` in the same change, and the plan or `notes/decisions.md` where the work changes them. Record what remains and the validation actually performed.
- Keep proposed ideas, built code and the maintainer's acceptance distinct. Do not mark work done that was not verified.