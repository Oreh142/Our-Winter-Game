using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vysota
{
    // Keep the four long loops out of the decompressed sample heap. Small one-shots
    // stay ready in PCM. Scope the rule to this game's audio names only.
    public sealed class FarmAudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if(!assetPath.StartsWith("Assets/Vysota/Audio/",StringComparison.Ordinal)) return;
            bool loop;
            switch(Path.GetFileName(assetPath))
            {
                case "Signals.ogg": case "Pressure.ogg": case "FieldAir.ogg": case "NightAir.ogg":
                    loop=true;
                    break;
                case "Click.wav": case "Step0.wav": case "Step1.wav": case "Step2.wav":
                case "Sow.wav": case "Gather.wav": case "Pour.wav": case "Refill.wav":
                case "Build.wav": case "Craft.wav": case "Swing.wav": case "Impact.wav":
                case "Depart.wav": case "Warning.wav": case "Clear.wav": case "Intruder.wav": case "Hurt.wav":
                    loop=false;
                    break;
                default: return;
            }
            var importer=(AudioImporter)assetImporter;
            var settings=importer.defaultSampleSettings;
            settings.loadType=loop?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=loop?AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
            settings.quality=.78f;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=!loop;
            importer.defaultSampleSettings=settings;
            importer.forceToMono=false;
        }
    }
}
