// "黑盒"工具脚本：将 AudioClip 转换为 .wav 格式的 byte[] 数组
using System;
using System.IO;
using UnityEngine;

public static class WavSaver
{
    private const int HEADER_SIZE = 44;
    public static byte[] Save(AudioClip clip)
    {
        using (var memoryStream = new MemoryStream()) {
            memoryStream.Seek(0, SeekOrigin.Begin);
            memoryStream.Write(new byte[HEADER_SIZE], 0, HEADER_SIZE);
            float[] data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            byte[] bytes = new byte[data.Length * 2];
            int rescaleFactor = 32767;
            for (int i = 0; i < data.Length; i++) {
                short temp = (short)(data[i] * rescaleFactor);
                BitConverter.GetBytes(temp).CopyTo(bytes, i * 2);
            }
            memoryStream.Write(bytes, 0, bytes.Length);
            memoryStream.Seek(0, SeekOrigin.Begin);
            memoryStream.Write(System.Text.Encoding.UTF8.GetBytes("RIFF"), 0, 4);
            memoryStream.Write(BitConverter.GetBytes(memoryStream.Length - 8), 0, 4);
            memoryStream.Write(System.Text.Encoding.UTF8.GetBytes("WAVE"), 0, 4);
            memoryStream.Write(System.Text.Encoding.UTF8.GetBytes("fmt "), 0, 4);
            memoryStream.Write(BitConverter.GetBytes(16), 0, 4);
            memoryStream.Write(BitConverter.GetBytes((short)1), 0, 2);
            memoryStream.Write(BitConverter.GetBytes((short)clip.channels), 0, 2);
            memoryStream.Write(BitConverter.GetBytes(clip.frequency), 0, 4);
            memoryStream.Write(BitConverter.GetBytes(clip.frequency * clip.channels * 2), 0, 4);
            memoryStream.Write(BitConverter.GetBytes((short)(clip.channels * 2)), 0, 2);
            memoryStream.Write(BitConverter.GetBytes((short)16), 0, 2);
            memoryStream.Write(System.Text.Encoding.UTF8.GetBytes("data"), 0, 4);
            memoryStream.Write(BitConverter.GetBytes(bytes.Length), 0, 4);
            return memoryStream.ToArray();
        }
    }
}