using System.Collections.Generic;
using UnityEngine;

namespace OutOfService
{
    /// <summary>
    /// 아이템을 주웠을 때 나는 효과음. 인벤토리에 들어오는 아이템과 마트·롯데월드의 전원 퓨즈 모두.
    /// 아이템 종류에 따라 재질이 다른 소리: 열쇠·건전지·퓨즈 = 금속, 소모품 = 병, 도구 = 단단한 판, 기타 = 일반.
    /// PlayerController 가 자동으로 붙임. 소리는 Resources/PlayerAudio/Pickup (pickup_재질_번호).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerPickupSound : MonoBehaviour
    {
        [Tooltip("줍는 소리 크기")] [Range(0f, 1f)] public float volume = 0.7f;

        private PlayerInventory _inventory;
        private AudioSource _source;
        private readonly Dictionary<string, List<AudioClip>> _clips = new Dictionary<string, List<AudioClip>>();
        private int _last = -1;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            foreach (var clip in Resources.LoadAll<AudioClip>("PlayerAudio/Pickup"))
            {
                // pickup_metal_1 → "metal"
                string[] parts = clip.name.Split('_');
                string key = parts.Length >= 2 ? parts[1] : "generic";
                if (!_clips.TryGetValue(key, out var list)) _clips[key] = list = new List<AudioClip>();
                list.Add(clip);
            }
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            if (_inventory != null) _inventory.onItemAdded.AddListener(OnItemAdded);
            MarketGame.FuseCollected += OnFuseCollected;
        }

        private void OnDisable()
        {
            if (_inventory != null) _inventory.onItemAdded.RemoveListener(OnItemAdded);
            MarketGame.FuseCollected -= OnFuseCollected;
        }

        private void OnItemAdded(ItemData item, int amount)
        {
            string kind = "generic";
            if (item != null)
            {
                switch (item.type)
                {
                    case ItemType.Key:
                    case ItemType.Battery: kind = "metal"; break;
                    case ItemType.Consumable: kind = "glass"; break;
                    case ItemType.Tool: kind = "tool"; break;
                }
            }
            Play(kind);
        }

        private void OnFuseCollected(int have, int need) { Play("metal"); }

        private void Play(string kind)
        {
            if (!_clips.TryGetValue(kind, out var list) || list.Count == 0)
                if (!_clips.TryGetValue("generic", out list) || list.Count == 0) return;
            int i = Random.Range(0, list.Count);
            if (list.Count > 1 && i == _last) i = (i + 1) % list.Count; // 같은 소리 연달아 안 나게
            _last = i;
            _source.pitch = Random.Range(0.96f, 1.04f);
            _source.PlayOneShot(list[i], volume);
        }
    }
}
