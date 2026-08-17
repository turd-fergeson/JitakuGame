# Voiceover pipeline

## The one rule

**Voiceover freezes writing.** Once a line is recorded, editing it costs money and another
session. Sequence every scene as: write - playtest text-only - lock the scene - record.
Never record dialogue you are still designing.

## How playback works

Dialogue System plays a clip automatically when its filename matches the line's
**entrytag**, a stable generated id. That means voiceover scales without per-line wiring -
drop correctly named files in and they play.

Set the entrytag format on the Dialogue Manager to **Title_ActorName_ID** and never change
it. Changing the format renames every expected file and orphans every recording you already
paid for.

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
6. **Edit and name.** `Assets/Audio/VO/<Actor>/<entrytag>.wav`, 48 kHz 24-bit mono.
7. **Export the voiceover asset list** from Dialogue System to confirm every expected
   filename exists.

## Storage

The slice can load from `Resources` through `ResourcesVoiceOverResolver`. Move to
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
