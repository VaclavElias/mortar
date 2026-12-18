# Seasons

The maintainer approved the interactive design on 2026-12-18. The implementation in 0.1.19.0 is ready for review. The [README](../../README.md) covers the site options and the [repository guidance](../../.github/copilot-instructions.md) describes the artwork and personal settings.

## Open

- Review the park on the welcome page and the smaller details in the header and footer. Automatic uses northern seasons by UTC month, with the first snow on autumn trees in December, January and February.
- Consider the logo and favicon suggestions separately. The existing mark is still in use.
- A real device with reduced motion enabled and other browser engines remain unchecked. The motion switch and the site setting were tested separately. No external sign-in or deployment was part of this review.

## Checked on 2026-12-18

- The solution built with no warnings using `-p:BaseOutputPath=bin/SeasonReview/` because IIS Express held the usual output. All 250 tests passed, including the calendar, site and personal overrides, older settings, saving choices and read-only access. `npm run css:check` passed.
- On localhost with a separate LocalDB database, tried the four seasons, both colour modes and no artwork. Checked the sky at 1023 and 1024 pixels, phone layouts down to 320 pixels, navigation to About and back, the motion switch, a saved choice across reloads, the read-only demo and sign-out on a short screen.
- With the site set to `None`, the welcome response omitted the artwork and picker. With a fixed autumn and zero drifting leaves, the park stayed still and the picker offered the site default without a motion switch.

The [queue](../now.md) tracks the review.