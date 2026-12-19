using System;
using UnityEngine;

namespace CurtainCall.Clap
{
    /// <summary>박수 판단 조절값. 소리 크기는 0(무음)~1(최대) 기준.</summary>
    [Serializable]
    public sealed class ClapAnalyzerSettings
    {
        [Tooltip("이 주파수(Hz)보다 낮은 소리는 걸러 내고 판단. 말소리(낮은 소리)는 줄고 박수(높은 소리)는 남음. 0이면 끔.")]
        [Range(0f, 4000f)] public float lowCutHz = 1500f;

        [Tooltip("이보다 큰 소리부터 박수인지 확인. 저장된 값(PlayerPrefs \"ClapThreshold\")이 있으면 그 값 사용.")]
        [Range(0.01f, 1f)] public float threshold = 0.15f;

        [Tooltip("소리가 최대 크기의 몇 배 아래로 줄면 '끝났다'고 볼지. 0.5면 절반. 조용해졌다고 보는 크기(threshold × 이 값)에도 사용.")]
        [Range(0.1f, 0.9f)] public float quietRatio = 0.5f;

        [Tooltip("박수로 인정하는 최대 소리 길이(초). 이보다 길게 이어지면 말소리로 보고 무시.")]
        [Range(0.02f, 0.2f)] public float maxClapLengthSeconds = 0.08f;

        [Tooltip("소리가 줄어든 뒤 이 시간(초)만큼 조용해야 박수로 인정.")]
        [Range(0f, 0.05f)] public float quietConfirmSeconds = 0.02f;

        [Tooltip("박수와 박수 사이 최소 간격(초). 이보다 가까운 소리는 무시.")]
        [Range(0.05f, 0.5f)] public float minClapGapSeconds = 0.1f;

        [Tooltip("직전 박수 후 이 시간(초) 안의 소리는 울림인지 확인. 직전 박수 크기 × echoRatio보다 작으면 무시.")]
        [Range(0.1f, 0.5f)] public float echoGuardSeconds = 0.25f;

        [Tooltip("울림 판단 기준. 0.5면 직전 박수 크기의 절반보다 작은 소리를 울림으로 봄.")]
        [Range(0f, 1f)] public float echoRatio = 0.5f;

        [Tooltip("박수 시작 후 20ms 평균 크기가 이 값 이하면 박수 세기 0.1. " +
                 "저장된 값(PlayerPrefs \"ClapSoftAverage\")이 있으면 그 값 사용.")]
        [Range(0.001f, 1f)] public float softClapAverage = 0.04f;

        [Tooltip("박수 평균 크기가 이 값 이상이면 박수 세기 1.0. 저장된 값(PlayerPrefs \"ClapLoudAverage\")이 있으면 그 값 사용.")]
        [Range(0.001f, 1f)] public float loudClapAverage = 0.13f;

        /// <summary>감도 배율. 실제 기준값 = threshold × 이 값. 클수록 덜 민감. 저장된 감도에서 채워짐.</summary>
        [NonSerialized] public float thresholdScale = 1f;

        /// <summary>실제로 판단에 쓰는 기준값.</summary>
        public float ActiveThreshold => threshold * thresholdScale;

        /// <summary>같은 값을 가진 복사본. 캘리브레이션에서 원본을 건드리지 않고 기준값만 바꿔 쓸 때 사용.</summary>
        public ClapAnalyzerSettings Clone() => (ClapAnalyzerSettings)MemberwiseClone();
    }
}
