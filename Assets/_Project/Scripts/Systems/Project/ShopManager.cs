using System.Collections.Generic;
using UnityEngine;
using CC.Core;
using CC.Systems.Stats;
using CC.Systems.SaveLoad;

namespace CC.Systems.Project
{
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        [Header("Shop Catalog")]
        [SerializeField] private List<ItemDefinitionSO> catalogItems = new List<ItemDefinitionSO>();

        [Header("Inventory / Owned Upgrades")]
        [SerializeField] private List<ItemDefinitionSO> ownedPermanentUpgrades = new List<ItemDefinitionSO>();

        public IReadOnlyList<ItemDefinitionSO> CatalogItems => catalogItems;
        public IReadOnlyList<ItemDefinitionSO> OwnedPermanentUpgrades => ownedPermanentUpgrades;

        public float TotalDevEfficiencyBoost { get; private set; } = 0f;
        public float TotalArtistEfficiencyBoost { get; private set; } = 0f;
        public float TotalDevFatigueReductionRate { get; private set; } = 0f;
        public float TotalHeroineFatigueReductionRate { get; private set; } = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ReloadAllItems();
            RecalculatePassives();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetForNewGame()
        {
            ownedPermanentUpgrades.Clear();
            RecalculatePassives();
        }

        public void ReloadAllItems()
        {
            catalogItems = ResourceDatabase.LoadAll<ItemDefinitionSO>("Items");
            Debug.Log($"[ShopManager] Loaded {catalogItems.Count} shop items from Resources/Items.");
        }

        public bool IsUpgradeOwned(string itemId)
        {
            return ownedPermanentUpgrades.Exists(item => item != null && string.Equals(item.itemId, itemId, System.StringComparison.OrdinalIgnoreCase));
        }

        public void RestoreOwnedUpgrades(List<string> upgradeIds)
        {
            if (catalogItems.Count == 0) ReloadAllItems();
            ownedPermanentUpgrades.Clear();
            if (upgradeIds != null && upgradeIds.Count > 0)
            {
                foreach (var id in upgradeIds)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    var found = catalogItems.Find(item => item != null && string.Equals(item.itemId, id, System.StringComparison.OrdinalIgnoreCase));
                    if (found != null && !ownedPermanentUpgrades.Contains(found))
                    {
                        ownedPermanentUpgrades.Add(found);
                    }
                }
            }
            RecalculatePassives();
            Debug.Log($"[ShopManager] Restored {ownedPermanentUpgrades.Count} owned upgrades and recalculated passives.");
        }

        public void SetCatalog(IEnumerable<ItemDefinitionSO> items)
        {
            catalogItems.Clear();
            if (items != null)
            {
                catalogItems.AddRange(items);
            }
        }

        public List<ItemDefinitionSO> GetItemsByStore(StoreType storeType)
        {
            if (catalogItems.Count == 0) ReloadAllItems();

            if (storeType == StoreType.All)
            {
                return new List<ItemDefinitionSO>(catalogItems);
            }

            return catalogItems.FindAll(item => item != null && (item.storeType == storeType || item.storeType == StoreType.All));
        }

        public void GrantItem(ItemDefinitionSO item)
        {
            if (item == null) return;
            if (item.itemType == ItemType.PermanentUpgrade && IsUpgradeOwned(item.itemId))
            {
                return;
            }

            var saveMgr = SaveManager.Instance;
            ApplyCodingSkillGrant(item, saveMgr);
            ApplyInstantItemEffects(item);

            if (item.itemType == ItemType.PermanentUpgrade)
            {
                RegisterPermanentUpgrade(item, saveMgr);
                Debug.Log($"[ShopManager] Granted permanent item: {item.itemName} (ID: {item.itemId})");
            }
            else
            {
                Debug.Log($"[ShopManager] Granted consumable/gift item: {item.itemName}");
            }

            EventBus.TriggerToast($"ได้รับไอเทม: {item.itemName}!", 3f);
        }

        public bool TryBuyItem(ItemDefinitionSO item) => TryBuyItem(item, out _);

        public bool TryBuyItem(ItemDefinitionSO item, out string message)
        {
            if (item == null)
            {
                message = "ไอเทมไม่ถูกต้อง";
                return false;
            }

            var statMgr = StatManager.Instance;
            if (statMgr == null)
            {
                message = "StatManager ไม่พร้อมทำงาน";
                return false;
            }

            if (item.itemType == ItemType.PermanentUpgrade && IsUpgradeOwned(item.itemId))
            {
                message = $"คุณมี {item.itemName} อยู่แล้ว!";
                return false;
            }

            var saveMgr = SaveManager.Instance;
            int currentSkill = saveMgr != null ? saveMgr.Progression.GetFlag("coding_skill_level", 1) : 1;
            if (item.requiredCodingSkillLevel > 0 && currentSkill < item.requiredCodingSkillLevel)
            {
                message = $"ต้องมีทักษะเขียนโค้ดระดับ {item.requiredCodingSkillLevel} ก่อนซื้อขั้นนี้! (ปัจจุบันระดับ {currentSkill})";
                return false;
            }

            if (statMgr.Money < item.price)
            {
                message = $"เงินไม่พอ! ต้องการ ${item.price} (มีอยู่ ${statMgr.Money})";
                return false;
            }

            statMgr.ModifyStat(StatType.Money, -item.price);
            ApplyCodingSkillGrant(item, saveMgr);
            ApplyInstantItemEffects(item);

            if (item.itemType == ItemType.PermanentUpgrade)
            {
                RegisterPermanentUpgrade(item, saveMgr);
                message = $"ซื้อสำเร็จ! ได้รับอัปเกรดถาวร: {item.itemName}";
            }
            else
            {
                message = $"ซื้อและใช้งานสำเร็จ: {item.itemName}";
            }

            Debug.Log($"[ShopManager] {message}");
            return true;
        }

        private void ApplyCodingSkillGrant(ItemDefinitionSO item, SaveManager saveMgr)
        {
            if (item.codingSkillLevelGrant <= 0 || saveMgr == null) return;
            int currentSkill = saveMgr.Progression.GetFlag("coding_skill_level", 1);
            int nextSkill = Mathf.Max(currentSkill, item.codingSkillLevelGrant);
            saveMgr.Progression.SetFlag("coding_skill_level", nextSkill);
            Debug.Log($"[ShopManager] Dev Coding Skill Level Up! Now Lv.{nextSkill}");
        }

        private void ApplyInstantItemEffects(ItemDefinitionSO item)
        {
            var statMgr = StatManager.Instance;
            if (statMgr == null) return;

            if (!Mathf.Approximately(item.devFatigueRecovery, 0f))
                statMgr.ModifyStat(StatType.PlayerFatigue, -item.devFatigueRecovery);
            if (!Mathf.Approximately(item.heroineFatigueRecovery, 0f))
                statMgr.ModifyStat(StatType.HeroineFatigue, -item.heroineFatigueRecovery);
            if (!Mathf.Approximately(item.affectionBonus, 0f))
                statMgr.ModifyStat(StatType.Affection, item.affectionBonus);
            if (!Mathf.Approximately(item.trustBonus, 0f))
                statMgr.ModifyStat(StatType.Trust, item.trustBonus);
            if (!Mathf.Approximately(item.houseworkSkillBonus, 0f))
                statMgr.ModifyStat(StatType.HouseworkSkill, item.houseworkSkillBonus);
        }

        private void RegisterPermanentUpgrade(ItemDefinitionSO item, SaveManager saveMgr)
        {
            if (!ownedPermanentUpgrades.Contains(item))
            {
                ownedPermanentUpgrades.Add(item);
            }
            if (saveMgr != null && !saveMgr.Progression.ownedUpgradeIds.Contains(item.itemId))
            {
                saveMgr.Progression.ownedUpgradeIds.Add(item.itemId);
            }
            RecalculatePassives();
        }

        private void RecalculatePassives()
        {
            TotalDevEfficiencyBoost = 0f;
            TotalArtistEfficiencyBoost = 0f;
            TotalDevFatigueReductionRate = 0f;
            TotalHeroineFatigueReductionRate = 0f;

            foreach (var item in ownedPermanentUpgrades)
            {
                if (item == null) continue;
                TotalDevEfficiencyBoost += item.devEfficiencyBoost;
                TotalArtistEfficiencyBoost += item.artistEfficiencyBoost;
                TotalDevFatigueReductionRate += item.devFatigueReductionRate;
                TotalHeroineFatigueReductionRate += item.heroineFatigueReductionRate;
            }
        }
    }
}
