# Voiceover pipeline

## The one rule

**Voiceover freezes writing.** Once a line is recorded, editing it costs money and another
session. Sequence every scene as: write - playtest text-only - lock the scene - record.
Never record dialogue you are still designing.

## How playback works

Dialogue System plays a clip automatically when its filename matches the line's
**entrytag**. No per-line wiring. Drop a correctly named file in
`Assets/Audio/VO/Resources/` and it plays.

**Locked format:** ConversationTitle_EntryID

Example: conversation `conv_dockyard_watchman`, entry 3 → `conv_dockyard_watchman_3.wav`

Set this on the Dialogue Manager (**Camera & Cutscene Settings → Entrytag Format**). Never
change it after you start recording — renaming the format orphans every clip.

Spoken NPC lines use the default sequence `AudioWait(entrytag)`. Player menu choices have
no Dialogue Text, so they have no clip. **Jitaku → Dialogue Workflow → List Expected VO
Files** prints every filename the current database expects.

Scratch TTS for the dockyard watchman is already in `Assets/Audio/VO/Resources/`. Replace
those files in place when real recordings exist — same names, no code change.

## Order of work

1. **Scratch first.** Synthesize or record placeholder yourself, so pacing and UI timing
   are proven before anyone is paid. articy's VO Extension can generate scratch takes for
   timing.
2. **Lock the scene.** No more edits to those lines.
3. **Export the recording script** from articy - Localization and Voice-over
   Export/Import.
4. **Budget the session** with articy's VO Report, which gives per-speaker word and line
   counts.
5. **Record.** The players voice their own characters.
6. **Edit and name.** `Assets/Audio/VO/Resources/<entrytag>.wav`, 48 kHz 24-bit mono.
   Use **List Expected VO Files** if you are unsure of the name.
7. **Export the voiceover asset list** from Dialogue System to confirm every expected
   filename exists.

## Storage

The slice loads from `Resources` (`Assets/Audio/VO/Resources/<entrytag>.wav`) through
`ResourcesVoiceOverResolver` and Dialogue System's `AudioWait(entrytag)`. Move to
Addressables before the script grows past a few hundred lines, because everything under a
`Resources` folder is loaded into memory at startup.

To switch, implement `IVoiceOverResolver` against Addressables and register it:

```csharp
public class AddressablesVoiceOverResolver : IVoiceOverResolver
{
    public AudioClip Resolve(string entrytag)
    {
        // Addressables.LoadAssetAsync<AudioClip>($"VO/{entrytag}") and cache the handle.
        // Release handles when the conversation ends - VO is the largest streaming
        // category in the project and leaked handles will pin all of it in memory.
    }
}

VoiceOverService.Instance.UseResolver(new AddressablesVoiceOverResolver());
```

Nothing else changes: `VoiceOverService` is the only thing that touches clips.

Keep raw takes out of the repo. Commit edited final clips only; Git LFS tracks `.wav`,
`.flac`, `.ogg`, and `.mp3` already.

## Casting the players

Having the group voice their own characters is free, enthusiastic, perfectly cast, and the
best possible version of the internal-voices design.

It also makes them performers, so the rights conversation covers two things at once - see
[../legal/rights-and-release-template.md](../legal/rights-and-release-template.md). Get
that signed **before** the first recording session, not after.
