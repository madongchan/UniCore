using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 다시 찍는 법:
// 1. 이름에 ~가 없는 빈 프로젝트를 만듭니다(Documentation~/testing.md).
// 2. 이 폴더를 그 프로젝트의 Assets 아래에 복사합니다.
// 3. manifest.json에 com.unity.modules.imageconversion을 더하고, 환경 변수 UNICORE_FRAMES에 프레임을 쓸 폴더를 넣고 PlayMode 시험을 돌립니다. -nographics는 빼야 합니다.
// 4. python make-gif.py <프레임 폴더> <출력 gif> (Pillow가 필요합니다)
public sealed class Recorder
{
    private const int FramesPerSecond = 25;

    [UnityTest]
    public IEnumerator Record()
    {
        string folder = Environment.GetEnvironmentVariable("UNICORE_FRAMES");
        if (string.IsNullOrEmpty(folder))
        {
            Assert.Ignore("UNICORE_FRAMES가 없습니다.");
        }

        Directory.CreateDirectory(folder);
        Time.captureFramerate = FramesPerSecond;
        Demo demo = new GameObject("Demo").AddComponent<Demo>();
        var picture = new Texture2D(Demo.Width * 2, Demo.Height * 2, TextureFormat.RGB24, false);
        int count = Mathf.RoundToInt(Demo.LoopSeconds * FramesPerSecond);
        try
        {
            // 첫 바퀴는 버리고 두 번째 바퀴를 찍어야 처음과 끝이 이어집니다.
            for (int i = 0; i < count * 2; i++)
            {
                yield return null;
                if (i < count)
                {
                    continue;
                }

                Canvas.ForceUpdateCanvases();
                demo.View.Render();
                RenderTexture.active = demo.View.targetTexture;
                picture.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, $"f{i - count:000}.png"), picture.EncodeToPNG());
                if (i % 25 == 0)
                {
                    Debug.Log($"frame {i} delta {Time.deltaTime} unscaled {Time.unscaledDeltaTime}");
                }
            }
        }
        finally
        {
            Time.captureFramerate = 0;
        }
    }
}
