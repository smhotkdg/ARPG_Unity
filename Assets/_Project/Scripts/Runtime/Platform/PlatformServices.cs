// u0.8.0 Steam 준비: 플랫폼 기능(업적·클라우드 저장) 인터페이스와 아무것도 하지 않는 기본 구현.
// Steamworks.NET(또는 Facepunch.Steamworks)을 넣을 때 SteamPlatformServices : IPlatformServices 를 만들고
// PlatformServices.Current 에 넣으면 된다. 게임 코드는 이 인터페이스만 부른다.
//
// 클라우드 저장: 세이브는 persistentDataPath/saves/<키>.json (FileSaveStore) — 파일 하나가 프로필 하나라
// Steam Auto-Cloud 를 쓸 경우 경로 "WinAppDataLocalLow/<회사>/<제품>/saves", 패턴 "*.json" 하나로 맞출 수 있다.
// (.bak·.tmp 는 올리지 않는다.) ISteamRemoteStorage 를 직접 쓸 경우 아래 CloudWrite/CloudRead 로.
using System;
using System.Collections.Generic;

namespace Game.Runtime.Platform
{
    public interface IPlatformServices
    {
        string Name { get; }
        bool Available { get; }
        /// <summary>업적 달성 (이미 달성했으면 무시)</summary>
        void UnlockAchievement(string id);
        /// <summary>통계 값 (진행형 업적용)</summary>
        void SetStat(string id, double value);
        /// <summary>클라우드 저장 사용 여부 (사용자 설정·플랫폼 상태)</summary>
        bool CloudEnabled { get; }
        bool CloudWrite(string key, string json);
        string CloudRead(string key);
        /// <summary>매 프레임 (콜백 펌프)</summary>
        void Tick();
        void Shutdown();
    }

    /// <summary>기본: 플랫폼 없음. 업적은 기록만 해 둔다 (디버그 확인용)</summary>
    public class NullPlatformServices : IPlatformServices
    {
        public readonly HashSet<string> Unlocked = new HashSet<string>();
        public readonly Dictionary<string, double> Stats = new Dictionary<string, double>();
        public string Name => "none";
        public bool Available => false;
        public bool CloudEnabled => false;
        public void UnlockAchievement(string id) { Unlocked.Add(id); }
        public void SetStat(string id, double value) { Stats[id] = value; }
        public bool CloudWrite(string key, string json) => false;
        public string CloudRead(string key) => null;
        public void Tick() { }
        public void Shutdown() { }
    }

    public static class PlatformServices
    {
        static IPlatformServices current;
        public static IPlatformServices Current { get => current ?? (current = new NullPlatformServices()); set { current?.Shutdown(); current = value; } }
        /// <summary>게임 사건 → 업적 id 연결 자리 (업적 목록이 정해지면 채운다)</summary>
        public static void OnEvent(string ev, double value = 1)
        {
            try { Current.SetStat(ev, value); } catch (Exception) { }
        }
    }
}
