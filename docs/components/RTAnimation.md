# RTAnimation

Shared per-UI-thread animation scheduler using one WinForms timer for all active `RTAnimation` instances on that thread. Each animation uses elapsed-time cubic easing, supports restart/stop/dispose and removes itself from the scheduler when complete.
