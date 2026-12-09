using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Turns text into a spoken AudioClip. Implemented by CloudTTSEngine and LocalTTSEngine.
/// </summary>
public interface ITTSEngine
{
    Task<AudioClip> SynthesizeAsync(string text, string voiceId);
}
