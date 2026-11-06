// GENERATED DATA-ONLY BINDING. No original game/SDK methods or lifecycle behavior is implemented.
// Source: Scripts/Foundation.Audio/Foundation/Audio/SfxAsset.cs
// Original identity: Foundation.Audio :: Foundation.Audio.SfxAsset
// Original MonoScript GUID: 1a99ddd0f946b88fcf2f3899c19f62ed
// Public fields preserve editable serialized data and static scene/prefab references.
// Any type substitutions and limitations are listed in component-map.json.
namespace RoyalSmash.RecoveredData.Foundation_Audio.Foundation.Audio
{
    // ScriptableObject data container; original asset behavior is not implemented.
    public class SfxAsset : global::UnityEngine.ScriptableObject
    {
        // Original Foundation.Audio.SfxAsset :: SfxAsset
        public global::UnityEngine.Object m_sourceAsset;

        // Original Foundation.Audio.SfxAsset :: List<WeightedAudioData>
        public global::System.Collections.Generic.List<Data_WeightedAudioData_f4dfb650> m_audioDataList;

        // Original Foundation.Audio.SfxAsset :: float
        public float m_volume;

        // Original Foundation.Audio.SfxAsset :: float
        public float m_volumeVariance;

        // Original Foundation.Audio.SfxAsset :: float
        public float m_pitch;

        // Original Foundation.Audio.SfxAsset :: float
        public float m_pitchVariance;

        // Original Foundation.Audio.SfxAsset :: float
        public float m_cooldownSeconds;

    }

    // Editable serialized data only. Original identity: Foundation.Audio :: Core.Systems.AudioData
    [global::System.Serializable]
    public class Data_AudioData_85e957c6
    {
        // Original Core.Systems.AudioData :: AudioClip
        public global::UnityEngine.Object m_clip;

        // Original Core.Systems.AudioData :: float
        public float m_volume;

        // Original Core.Systems.AudioData :: float
        public float m_pitch;

    }

    // Editable serialized data only. Original identity: Foundation.Audio :: Common.Runtime.Audio.WeightedAudioData
    [global::System.Serializable]
    public class Data_WeightedAudioData_f4dfb650
    {
        // Original Common.Runtime.Audio.WeightedAudioData :: AudioData
        public Data_AudioData_85e957c6 Data;

        // Original Common.Runtime.Audio.WeightedAudioData :: float
        public float Weight;

    }

}
