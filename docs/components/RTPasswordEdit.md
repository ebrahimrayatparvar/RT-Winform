# RTPasswordEdit

Masked text field with show/hide toggle; `Text` returns the entered value.

The control also exposes `SelectAll()` and `Clear()` so dialogs can select an invalid password for immediate retry without reaching into the internal editor.

Masking is visual only, not encryption. The password is not serialized by the designer. Do not log or persist the plaintext value.
