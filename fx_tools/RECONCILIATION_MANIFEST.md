# `_unity_missile/Assets` Dangling `.meta` Reconciliation Manifest

- **Total audited**: 204
- **Recovered from sibling build directories**: 189 (156 exact GUID matches + 33 suit animation clips)
- **Missing assets reconciled**: 15 (8 FX/missile/hand PNGs reconstructed from `tex_index.json` matching exact dimensions/signatures/GUIDs + 7 unreferenced/non-effects orphaned `.meta`s pruned)
- **Remaining dangling `.meta` files**: 0

## Reconstructed Textures (8)
| Asset Path | GUID | Size | Mode | `tex_index.json` Ref |
|---|---|---|---|---|
| `fx_battle/Texture2D/LargeSplat2.png` | `2777e9b0b7538b441852c1c8f4d9c45a` | 128x128 | RGBA (ETC2_RGBA8) | `LargeSplat2-CAB-9f8bdcec6fcf0b4a4083d0250e6db6b6-12802671706463987850.png` |
| `fx_battle/Texture2D/aw_explosion_04.png` | `e83ca5070bd47d64097e62c1549a23ca` | 256x256 | RGB (ETC_RGB4) | `aw_explosion_04-CAB-36f7016d86a325f76f7c8903bff4f5c2-2042053640354833158.png` |
| `fx_battle/Texture2D/aw_fireline_01-CAB-16996484c8a8eced1cb073b72c13ca9b-4325083340061619221.png` | `9b28145674b7f634ab23e83a1792c9f3` | 128x128 | RGB (ETC_RGB4) | `aw_fireline_01-CAB-0f6daa889f5d8d533b2620cef78bdd7f-4325083340061619221.png` |
| `missile/missile_02.png` | `56f3736087601444f8ec09d58f8481cd` | 128x128 | RGB (ETC_RGB4) | `missile_02_-CAB-0f6daa889f5d8d533b2620cef78bdd7f-1678383254547824515.png` |
| `ult_hand/dust_stone.png` | `e3fe75d45243fd645b122b2f875cf1db` | 128x128 | RGB (ETC_RGB4) | `dust_stone.png` |
| `ult_hand/hand_attack.png` | `410e203416dff0c49bceea82718ed76c` | 256x256 | RGB (ETC_RGB4) | `hand_attack-CAB-16996484c8a8eced1cb073b72c13ca9b-7973151812591574891.png` |
| `ult_hand/shockwave_a.png` | `eb54df1f54039874eafe8ed87a0d484a` | 256x256 | RGBA (ETC2_RGBA8) | `ShockWave_A-CAB-9d8ee820331ddb8ca19391a7655fc94c-4554224445689892281.png` |
| `ult_hand/spark01.png` | `a83487f89014e0b44981fafa46941a75` | 256x256 | RGBA (ETC2_RGBA8) | `Sprite_spark01.png` |

## Pruned Orphaned `.meta` Files (7)
| `.meta` Target Path | GUID | Reason |
|---|---|---|
| `1204suit/Asset/1204_model 1Avatar.asset` | `8968b27052172194d9718c47f777d41e` | Unreferenced duplicate texture meta or missing non-effects suit Avatar asset |
| `1224suit/Asset/1224_model 1Avatar.asset` | `a911d1fc31beff34abf47000a16a3d35` | Unreferenced duplicate texture meta or missing non-effects suit Avatar asset |
| `missile_02_-CAB-70a450d54ab8087cac90bc1133aa4405-1678383254547824515.png` | `8d14653f2d1f8104db003d1bd115ebeb` | Unreferenced duplicate texture meta at root or 1184suit |
| `missile_02_-CAB-70a450d54ab8087cac90bc1133aa4405-1678383254547824515 1.png` | `5d27c2b4fa96b7e498137aac505281eb` | Unreferenced duplicate texture meta at root or 1184suit |
| `missile_02_-CAB-70a450d54ab8087cac90bc1133aa4405-1678383254547824515 2.png` | `bb8da726d0d317e48ae745014d9fd732` | Unreferenced duplicate texture meta at root or 1184suit |
| `missile_02_-CAB-70a450d54ab8087cac90bc1133aa4405-1678383254547824515 3.png` | `f188d3095041adf4caf602d70b91ea47` | Unreferenced duplicate texture meta at root or 1184suit |
| `1184suit/Texture2D/Nexon_full.png` | `c6f48839512502748b810f7ecd7e62b2` | Unreferenced duplicate texture meta at root or 1184suit |

## Recovered Suit Animation Clips (33)
| Asset Path | GUID | Source |
|---|---|---|
| `1204suit/AnimationClip/suit_ability_ready.anim` | `11682e91f01d0464fbe46c1d705ed418` | `_quarantine_20261031_draft_run2/Assets/202suit/AnimationClip/suit_ability_ready.anim` |
| `1204suit/AnimationClip/suit_appear.anim` | `d9db1c4eec21cc94e9bef959b0fd773c` | `_unity_draft/Assets/202suit/AnimationClip/suit_appear.anim` |
| `1204suit/AnimationClip/suit_attack_action.anim` | `86edde6b6fb137d40a191c3904c77683` | `_unity_batch/Assets/202suit/AnimationClip/suit_attack_action.anim` |
| `1204suit/AnimationClip/suit_attack_ready.anim` | `9d9fd1244d3003441aafa40184e21d19` | `_unity_batch/Assets/202suit/AnimationClip/suit_attack_ready.anim` |
| `1204suit/AnimationClip/suit_ex_idle.anim` | `87b5ad1b5d7da834793d865b7d3ff8e6` | `_unity_batch/Assets/202suit/AnimationClip/suit_ex_idle.anim` |
| `1204suit/AnimationClip/suit_hurt.anim` | `186fba5fc7634484eb9eb21c611eb38e` | `suits/rig708_idle/animation/suit_hurt.anim` |
| `1204suit/AnimationClip/suit_idle.anim` | `e0c02a78c5d15cc439f05a5ac3f968f3` | `_unity_draft/Assets/202suit/AnimationClip/suit_idle.anim` |
| `1204suit/AnimationClip/suit_move.anim` | `9e27a6ba3f132bb4693fecd81d1a59ff` | `suits/rig708_idle/animation/suit_move.anim` |
| `1204suit/AnimationClip/suit_skill_action.anim` | `22736538d5b36eb498d6d2aa1838a03d` | `suits/rig708_idle/animation/suit_skill_action.anim` |
| `1204suit/AnimationClip/suit_skill_ready.anim` | `e429e9a1a5c1be745ae1ca407765f07a` | `_quarantine_20261031_draft_run2/Assets/202suit/AnimationClip/suit_skill_ready.anim` |
| `1224suit/AnimationClip/suit_ability_action.anim` | `3e14c48d534fe084f80bcf1c1402d320` | `_unity_batch/Assets/202suit/AnimationClip/suit_ability_action.anim` |
| `1224suit/AnimationClip/suit_ability_ready.anim` | `cb1155467328e4349b8cf2f2073b40f2` | `_quarantine_20261031_draft_run2/Assets/202suit/AnimationClip/suit_ability_ready.anim` |
| `1224suit/AnimationClip/suit_appear.anim` | `2973f52a2cbe3fb47bae3afa3f324b7d` | `_unity_draft/Assets/202suit/AnimationClip/suit_appear.anim` |
| `1224suit/AnimationClip/suit_attack_action.anim` | `536c5935f22a5554f91b1f4ab829da31` | `_unity_batch/Assets/202suit/AnimationClip/suit_attack_action.anim` |
| `1224suit/AnimationClip/suit_attack_ready.anim` | `81e6c023dd201dc4e9e76bd6d8ec7d8b` | `_unity_batch/Assets/202suit/AnimationClip/suit_attack_ready.anim` |
| `1224suit/AnimationClip/suit_ex_idle.anim` | `47a394636fa723746a5499e729473f1a` | `_unity_batch/Assets/202suit/AnimationClip/suit_ex_idle.anim` |
| `1224suit/AnimationClip/suit_hurt.anim` | `055cab5eed5c87e4bb2006c86c45525a` | `suits/rig708_idle/animation/suit_hurt.anim` |
| `1224suit/AnimationClip/suit_idle.anim` | `7da69e57619d28347812d8ab1591ced1` | `_unity_draft/Assets/202suit/AnimationClip/suit_idle.anim` |
| `1224suit/AnimationClip/suit_move.anim` | `0cf5a68e4cc9f594980f02dc71120d73` | `suits/rig708_idle/animation/suit_move.anim` |
| `1224suit/AnimationClip/suit_skill_action.anim` | `a368e025cb50ed44a8dbc3c3e4fef4a3` | `suits/rig708_idle/animation/suit_skill_action.anim` |
| `1224suit/AnimationClip/suit_skill_ready.anim` | `4d061cd9edcb8cc428589b0f9d307cee` | `_quarantine_20261031_draft_run2/Assets/202suit/AnimationClip/suit_skill_ready.anim` |
| `1184suit/AnimationClip/suit_ability_action.anim` | `a866d61d45db91d4cacb377102e273f3` | `suits/rig1184_idle/animation/suit_ability_action.anim` |
| `1184suit/AnimationClip/suit_ability_ready.anim` | `e860c52b96451ed4cacf3ec4851cbc26` | `suits/rig1184_idle/animation/suit_ability_ready.anim` |
| `1184suit/AnimationClip/suit_appear.anim` | `495a4082de61ef34c9d5fadb887f75c3` | `suits/rig1184_idle/animation/suit_appear.anim` |
| `1184suit/AnimationClip/suit_attack_action.anim` | `d3f9388e3a54e5c4cbebb5d328be5765` | `suits/rig1184_idle/animation/suit_attack_action.anim` |
| `1184suit/AnimationClip/suit_attack_ready.anim` | `d7d18506a318f9e499486ee01fd2ace4` | `suits/rig1184_idle/animation/suit_attack_ready.anim` |
| `1184suit/AnimationClip/suit_ex_idle.anim` | `09bc32c0008acd548b0d7a54af318f42` | `suits/rig1184_idle/animation/suit_ex_idle.anim` |
| `1184suit/AnimationClip/suit_hurt.anim` | `ed120817964c5254d8fbd13f7f5ee507` | `suits/rig1184_idle/animation/suit_hurt.anim` |
| `1184suit/AnimationClip/suit_idle.anim` | `66062a891c0f26e4cbe85d1f4774c245` | `suits/rig1184_idle/animation/suit_idle.anim` |
| `1184suit/AnimationClip/suit_move.anim` | `0e46e2fec3ae39a498d164ec38bd972a` | `suits/rig1184_idle/animation/suit_move.anim` |
| `1184suit/AnimationClip/suit_skill_action.anim` | `5513c32d121a6e34d849bf50719e7595` | `suits/rig1184_idle/animation/suit_skill_action.anim` |
| `1184suit/AnimationClip/suit_skill_ready.anim` | `0c9406163082772489d053933805ed37` | `suits/rig1184_idle/animation/suit_skill_ready.anim` |
| `1204suit/AnimationClip/suit_ability_action.anim` | `60a473148345a0d4c9b4e7e0eb5a2b7f` | `_unity_batch/Assets/202suit/AnimationClip/suit_ability_action.anim` |

## Recovered by Exact GUID (156)
| Asset Path | GUID | Source |
|---|---|---|
| `BuildSuitBatch.cs` | `1d6dd567b28587b4f919e2c40aceb094` | `_quarantine_20261031_draft_run1/Assets/BuildSuitBatch.cs` |
| `ColorLaserFx.cs` | `0c30c74f463e4194a82efdce32edf61e` | `_quarantine_20261117_redtune_copy/Assets/ColorLaserFx.cs` |
| `LaserTipRebuild.cs` | `7ac17c513b96def4d9d3a96c7a24dfb7` | `_unity_draft/Assets/LaserTipRebuild.cs` |
| `LinkSuitClips.cs` | `f7a98b1467dab804bb736cca3d081d7c` | `_quarantine_20261031_draft_run1/Assets/LinkSuitClips.cs` |
| `PurpleLaserFx.cs` | `7544b276a45f268478ae65f6104245e2` | `_quarantine_20261117_redtune_copy/Assets/PurpleLaserFx.cs` |
| `RecipeDraftFx.cs` | `cbd2f61c4ad89ce47aa85ed45209c472` | `_quarantine_20261117_redtune_copy/Assets/RecipeDraftFx.cs` |
| `SuitClipTools.cs` | `db1358cbfed43484fae80f6573ea6c03` | `_quarantine_20261031_draft_run2/Assets/SuitClipTools.cs` |
| `SuitFbxAssemble.cs` | `beaeb325e685b1941a630bfe3a9187ab` | `_unity_batch/Assets/SuitFbxAssemble.cs` |
| `1184suit/Avatar/1184_model 1Avatar.asset` | `e49b0244f1325bd4799d8da24c7f74aa` | `_unity_batch/Assets/1184suit/Avatar/1184_model 1Avatar.asset` |
| `1184suit/GameObject/1184_model 1.prefab` | `b3b8c117fa8c4254e9ce0ebf5db84ce3` | `_quarantine_20261031_draft_run1/Assets/1184suit/GameObject/1184_model 1.prefab` |
| `1184suit/Mesh/1184.asset` | `d19412c11ea07d3478f468326d5a427c` | `s1184_export/ExportedProject/Assets/Mesh/1184.asset` |
| `1184suit/Texture2D/1184_01.png` | `1aa2ba4653d657d4ca8582f773db3357` | `_unity_batch/Assets/1184suit/Texture2D/1184_01.png` |
| `1204suit/Asset/1204.asset` | `067d6c619e1baa34f8e38c85e2694721` | `_quarantine_20261031_draft_run1/Assets/1204suit/Asset/1204.asset` |
| `1204suit/GameObject/1204_model 1_fixed.prefab` | `f9796eb13550311478f61515f43cd487` | `_quarantine_20261031_draft_run2/Assets/1204suit/GameObject/1204_model 1_fixed.prefab` |
| `1204suit/Texture2D/1204_01.png` | `693571725f21f2f48b6d664782ebeaa3` | `_unity_batch/Assets/1204suit/Texture2D/1204_01.png` |
| `1224suit/Asset/1224.asset` | `491747aa9e713614ebd181db06f0ea6c` | `_quarantine_20261031_draft_run1/Assets/1224suit/Asset/1224.asset` |
| `1224suit/GameObject/1224_model 1.prefab` | `f3b1280c8918e8e4aa84eacf9f1aacd4` | `_unity_batch/Assets/1224suit/GameObject/1224_model 1.prefab` |
| `1224suit/GameObject/1224_model 1_fixed.prefab` | `1bad6fe5f8ff3be479c2b88e04539ac9` | `_quarantine_20261031_draft_run2/Assets/1224suit/GameObject/1224_model 1_fixed.prefab` |
| `1224suit/Texture2D/1224_01.png` | `0f176c4271a7ce245816853b2311d4dd` | `_quarantine_20261031_draft_run2/Assets/1224suit/Texture2D/1224_01.png` |
| `202suit/AnimationClip/suit_ability_action.anim` | `fcc67fdcd766c154aad2cddcc26c78dc` | `_unity_batch/Assets/202suit/AnimationClip/suit_ability_action.anim` |
| `202suit/AnimationClip/suit_ability_ready.anim` | `31969ccf8c6d8344399735371e8e1f01` | `_quarantine_20261031_draft_run2/Assets/202suit/AnimationClip/suit_ability_ready.anim` |
| `202suit/AnimationClip/suit_appear.anim` | `508c63e908d569947807bdb14449bd31` | `_unity_draft/Assets/202suit/AnimationClip/suit_appear.anim` |
| `202suit/AnimationClip/suit_attack_action.anim` | `565e624790a89ca4eb23a5d630728753` | `_unity_batch/Assets/202suit/AnimationClip/suit_attack_action.anim` |
| `202suit/AnimationClip/suit_attack_ready.anim` | `c0dae505e6caf79488b6df1e421d3429` | `_unity_batch/Assets/202suit/AnimationClip/suit_attack_ready.anim` |
| `202suit/AnimationClip/suit_ex_idle.anim` | `12758386d8428714082f56f1fcf5110b` | `_unity_batch/Assets/202suit/AnimationClip/suit_ex_idle.anim` |
| `202suit/AnimationClip/suit_idle.anim` | `374b97cf3da4c484882a013850773c49` | `_unity_draft/Assets/202suit/AnimationClip/suit_idle.anim` |
| `202suit/AnimationClip/suit_move.anim` | `d372b4abf4f243046aa3bbce78362bd5` | `_quarantine_20261031_draft_run1/Assets/202suit/AnimationClip/suit_move.anim` |
| `202suit/AnimationClip/suit_skill_action.anim` | `a8084052ba6c4404e893e1ba651a2fa2` | `_quarantine_20261031_draft_run1/Assets/202suit/AnimationClip/suit_skill_action.anim` |
| `202suit/AnimationClip/suit_skill_ready.anim` | `7b1583cb9c3e9ec40b546a8e19d7f735` | `_quarantine_20261031_draft_run2/Assets/202suit/AnimationClip/suit_skill_ready.anim` |
| `202suit/Asset/202_model 1Avatar.asset` | `f81188393954a0b4b9865a72dcd80996` | `_quarantine_20261031_draft_run1/Assets/202suit/Asset/202_model 1Avatar.asset` |
| `202suit/Asset/body_upper.asset` | `3c692e2792800854595e2857a4bc965d` | `_quarantine_20261117_redtune_copy/Assets/202suit/Asset/body_upper.asset` |
| `202suit/GameObject/prefab_model.prefab` | `1b1f6a1613d726d41a6e3623733f66ff` | `_quarantine_20261031_draft_run2/Assets/202suit/GameObject/prefab_model.prefab` |
| `202suit/GameObject/prefab_model_fixed.prefab` | `9bf863f45220dbd40874542faffcd3c3` | `_quarantine_20261031_draft_run1/Assets/202suit/GameObject/prefab_model_fixed.prefab` |
| `202suit/Texture2D/202_unite_tex_03.png` | `ea7c47f73b7e1a043886f0c59d5be156` | `_unity_batch/Assets/202suit/Texture2D/202_unite_tex_03.png` |
| `316suit/AnimationClip/suit_ability_action.anim` | `619eb4fc62b48a544bdde096c2a9b9f3` | `_quarantine_20261031_draft_run2/Assets/316suit/AnimationClip/suit_ability_action.anim` |
| `316suit/AnimationClip/suit_appear.anim` | `9e92c58a213b6ea40af3b0dc48b2328d` | `_quarantine_20261031_draft_run1/Assets/316suit/AnimationClip/suit_appear.anim` |
| `316suit/AnimationClip/suit_attack_action.anim` | `a4b1f278c3bca6643b9e309d68c252ce` | `_quarantine_20261031_draft_run1/Assets/316suit/AnimationClip/suit_attack_action.anim` |
| `316suit/AnimationClip/suit_attack_ready.anim` | `00f9028416e56f94d93af9f0b4048526` | `_quarantine_20261031_draft_run1/Assets/316suit/AnimationClip/suit_attack_ready.anim` |
| `316suit/AnimationClip/suit_ex_idle.anim` | `161a9df842e15ae449f6fe1e65e6ac56` | `_quarantine_20261031_draft_run2/Assets/316suit/AnimationClip/suit_ex_idle.anim` |
| `316suit/AnimationClip/suit_hurt.anim` | `e655b71a254357b478a4272b4075db60` | `_unity_draft/Assets/316suit/AnimationClip/suit_hurt.anim` |
| `316suit/AnimationClip/suit_idle.anim` | `a20e8dcb39b36bf42b38157798b664c0` | `_unity_batch/Assets/316suit/AnimationClip/suit_idle.anim` |
| `316suit/AnimationClip/suit_move.anim` | `052e1d084d9964f49892028969ef7356` | `_unity_batch/Assets/316suit/AnimationClip/suit_move.anim` |
| `316suit/AnimationClip/suit_skill_action.anim` | `923cafcdd1622664093390d7664bd138` | `_unity_batch/Assets/316suit/AnimationClip/suit_skill_action.anim` |
| `316suit/Asset/316_A_Big.asset` | `05f98e4718f9d754fa2704743bd134ca` | `_quarantine_20261031_draft_run1/Assets/316suit/Asset/316_A_Big.asset` |
| `316suit/Asset/316_model 1Avatar.asset` | `6eb3f80008b83d042823633774ceea0b` | `_unity_batch/Assets/316suit/Asset/316_model 1Avatar.asset` |
| `316suit/GameObject/prefab_model.prefab` | `b028d29e16aee95448100989237d74df` | `_unity_batch/Assets/316suit/GameObject/prefab_model.prefab` |
| `316suit/GameObject/prefab_model_fixed.prefab` | `f5b18311880eadb4383dcf32abef2ac4` | `_quarantine_20261117_redtune_copy/Assets/316suit/GameObject/prefab_model_fixed.prefab` |
| `316suit/Texture2D/suit_316_00.png` | `2fe32f90b00a348498a6ab99ecf769a4` | `_quarantine_20261031_draft_run1/Assets/316suit/Texture2D/suit_316_00.png` |
| `424suit/clips/suit_ability_ready_1.anim` | `0092f444d6a74784abd3a58aa0d0101f` | `_unity_batch/Assets/424suit/clips/suit_ability_ready_1.anim` |
| `424suit/clips/suit_appear_2.anim` | `491dda33b3a17d84f9c3ccff63562655` | `_unity_batch/Assets/424suit/clips/suit_appear_2.anim` |
| `424suit/clips/suit_attack_action_4.anim` | `3ed69f22b19b09644aad8a13346eeaa8` | `_unity_batch/Assets/424suit/clips/suit_attack_action_4.anim` |
| `424suit/clips/suit_attack_ready.anim` | `3a53a2c7c35daf147872e4de68a48746` | `_unity_draft/Assets/424suit/clips/suit_attack_ready.anim` |
| `424suit/clips/suit_hurt_3.anim` | `da44b1ebaa82f7340953ffbc052c17f7` | `_quarantine_20261031_draft_run1/Assets/424suit/clips/suit_hurt_3.anim` |
| `424suit/clips/suit_idle_3.anim` | `943b917261eeac342abb8a4127f5725a` | `_quarantine_20261031_draft_run1/Assets/424suit/clips/suit_idle_3.anim` |
| `424suit/clips/suit_move.anim` | `91f174738ae68cf4a802e5b77d850b05` | `_quarantine_20261031_draft_run2/Assets/424suit/clips/suit_move.anim` |
| `424suit/clips/suit_skill_action_1.anim` | `465876b47fe0bdd4eb1f59668503c0f6` | `_quarantine_20261031_draft_run2/Assets/424suit/clips/suit_skill_action_1.anim` |
| `424suit/clips/suit_skill_ready_1.anim` | `7b0a36bed6a92144f95b27760dab5acd` | `_quarantine_20261117_redtune_copy/Assets/424suit/clips/suit_skill_ready_1.anim` |
| `424suit/GameObject/424-mesh 1.asset` | `37cbad4a6a32acf4398131336feace71` | `_unity_batch/Assets/424suit/GameObject/424-mesh 1.asset` |
| `424suit/GameObject/424_SS_Medium_Distant_01.png` | `3a9c27364d362ee4fb1315fcaf5f9192` | `_unity_batch/Assets/424suit/GameObject/424_SS_Medium_Distant_01.png` |
| `424suit/GameObject/424_model 1.prefab` | `d735b299e0c1ec441873add7652688da` | `_quarantine_20261031_draft_run2/Assets/424suit/GameObject/424_model 1.prefab` |
| `424suit/GameObject/424_model 1Avatar.asset` | `324698dd37057a247802e0a45cff4164` | `_quarantine_20261117_redtune_copy/Assets/424suit/GameObject/424_model 1Avatar.asset` |
| `424suit/GameObject/Object001.asset` | `15eae7cd736bb4c4f843556d342ec0c5` | `_quarantine_20261117_redtune_copy/Assets/424suit/GameObject/Object001.asset` |
| `424suit/GameObject/Object002.asset` | `85015a4f34a42284a99ca9bf529f0162` | `_quarantine_20261031_draft_run1/Assets/424suit/GameObject/Object002.asset` |
| `424suit/GameObject/Object004.asset` | `547e4612b9be85e4596648720a92ac2f` | `_quarantine_20261031_draft_run2/Assets/424suit/GameObject/Object004.asset` |
| `424suit/GameObject/Object005.asset` | `0baedb6c133cde74ea5ff488fa35ff72` | `_unity_batch/Assets/424suit/GameObject/Object005.asset` |
| `424suit/GameObject/Object006.asset` | `96f28fb79844449498d9272f312e43d2` | `_unity_batch/Assets/424suit/GameObject/Object006.asset` |
| `424suit/GameObject/Object007.asset` | `6e4bc8797813b1a4fa3ab43a7506aef9` | `_unity_batch/Assets/424suit/GameObject/Object007.asset` |
| `424suit/GameObject/Object008.asset` | `6e9a764ce12dffa49acb6136a1111287` | `_unity_batch/Assets/424suit/GameObject/Object008.asset` |
| `424suit/GameObject/Object009.asset` | `bb79cdbc31f55f14da75d3bfe83d9f28` | `_unity_draft/Assets/424suit/GameObject/Object009.asset` |
| `424suit/GameObject/prefab_model.prefab` | `47ed4ef315fd78245b0a12f2049589e4` | `_quarantine_20261031_draft_run1/Assets/424suit/GameObject/prefab_model.prefab` |
| `424suit/GameObject/prefab_model_fixed.prefab` | `c767f741c7022724481bc9b82cd58b89` | `_quarantine_20261031_draft_run1/Assets/424suit/GameObject/prefab_model_fixed.prefab` |
| `9001suit/crimson_vanguard.fbx` | `273957568b6b08d42aea0abcefeaaf61` | `_quarantine_20261117_redtune_copy/Assets/9001suit/crimson_vanguard.fbx` |
| `9001suit/cv_diffuse.png` | `53efa6201229ba241b17f5d843435f04` | `_unity_batch/Assets/9001suit/cv_diffuse.png` |
| `9001suit/AnimationClip/1184/suit_ex_idle.anim` | `dba5ec75c5c3a224fb8a2f9cc8996609` | `_unity_batch/Assets/9001suit/AnimationClip/1184/suit_ex_idle.anim` |
| `9001suit/AnimationClip/1184/suit_idle.anim` | `6116de9c22e6fa341bb04cacfdf06746` | `_quarantine_20261031_draft_run1/Assets/9001suit/AnimationClip/1184/suit_idle.anim` |
| `9001suit/AnimationClip/784/suit_ability_action.anim` | `e133cabfc8dbb7f4086156dc9d60d38c` | `_unity_draft/Assets/9001suit/AnimationClip/784/suit_ability_action.anim` |
| `9001suit/AnimationClip/784/suit_appear.anim` | `4e2a28b7e31f4c7448f50ebb4a22bb9a` | `_unity_draft/Assets/9001suit/AnimationClip/784/suit_appear.anim` |
| `9001suit/AnimationClip/784/suit_attack_action.anim` | `98ce8b50cd0bf384080d98c63c9c1112` | `_quarantine_20261031_draft_run1/Assets/9001suit/AnimationClip/784/suit_attack_action.anim` |
| `9001suit/AnimationClip/784/suit_attack_ready.anim` | `8ca8b7f6829f1334aad994e3fbc7279b` | `_quarantine_20261031_draft_run2/Assets/9001suit/AnimationClip/784/suit_attack_ready.anim` |
| `9001suit/AnimationClip/784/suit_hurt.anim` | `c3115a291a5997b4687b7fbc3bb2b60f` | `_quarantine_20261031_draft_run2/Assets/9001suit/AnimationClip/784/suit_hurt.anim` |
| `9001suit/AnimationClip/784/suit_move.anim` | `d41140108771c154da6276da10f58a47` | `_quarantine_20261031_draft_run1/Assets/9001suit/AnimationClip/784/suit_move.anim` |
| `9001suit/AnimationClip/784/suit_skill_action.anim` | `20066cccf389ced4385bf1e10251e1f8` | `_unity_batch/Assets/9001suit/AnimationClip/784/suit_skill_action.anim` |
| `9001suit/AnimationClip/784/suit_skill_ready.anim` | `a54214007d19acc40a3c4d7fe1fed592` | `_unity_draft/Assets/9001suit/AnimationClip/784/suit_skill_ready.anim` |
| `9001suit/Avatar/9001Avatar.asset` | `3eca23a88c14cf64084a410ba3e51301` | `_quarantine_20261117_redtune_copy/Assets/9001suit/Avatar/9001Avatar.asset` |
| `9001suit/Mesh/cv_low.asset` | `8666152c16834604f92b4fa201cbce7d` | `_quarantine_20261031_draft_run2/Assets/9001suit/Mesh/cv_low.asset` |
| `fx_battle/AnimationClip/yellow_cylinder_02.anim` | `d17170fd1cfa4d94ca96aff221480d43` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/AnimationClip/yellow_cylinder_02.anim` |
| `fx_battle/AnimationClip/yellow_cylinder_03.anim` | `6ae288e72a8080c41a7c8af12cbf1cff` | `sfx_battle_export/ExportedProject/Assets/AnimationClip/yellow_cylinder_03.anim` |
| `fx_battle/AnimationClip/yellow_cylinder_04.anim` | `6057c92a7fa59564fa3605968a1fcebe` | `sfx_battle_export/ExportedProject/Assets/AnimationClip/yellow_cylinder_04.anim` |
| `fx_battle/Avatar/GameObject/306_melee_attack_action.prefab` | `0f09f37706ad64846b81592e66307de4` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Avatar/GameObject/306_melee_attack_action.prefab` |
| `fx_battle/Avatar/GameObject/708_melee_attack_action.prefab` | `371268eba86d02b488e98d6ec71f3a00` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Avatar/GameObject/708_melee_attack_action.prefab` |
| `fx_battle/Avatar/GameObject/784_bullet_attack_action.prefab` | `091958921c6ab6c439e05d0ccfe81bf4` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Avatar/GameObject/784_bullet_attack_action.prefab` |
| `fx_battle/Avatar/GameObject/784_bullet_attack_projectile.prefab` | `625f2906158273d4d956a48010a878f7` | `_unity_batch/Assets/fx_battle/Avatar/GameObject/784_bullet_attack_projectile.prefab` |
| `fx_battle/Avatar/GameObject/battle_check_off.prefab` | `82d98d29f51378a4f9354a3d8b5b525a` | `_unity_batch/Assets/fx_battle/Avatar/GameObject/battle_check_off.prefab` |
| `fx_battle/Avatar/GameObject/battle_check_on.prefab` | `0f9c8c7ad6fb45f4c8b6189e0d76faa4` | `_unity_batch/Assets/fx_battle/Avatar/GameObject/battle_check_on.prefab` |
| `fx_battle/Avatar/GameObject/booster_ally.prefab` | `fbf06fc63887fd04da4eb53e8815b689` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Avatar/GameObject/booster_ally.prefab` |
| `fx_battle/Avatar/GameObject/booster_enemy.prefab` | `715603ee89839df4eb568ecd5f95561a` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Avatar/GameObject/booster_enemy.prefab` |
| `fx_battle/Avatar/GameObject/dash_ally_booster.prefab` | `cf40c369041357045a5bb35dca08c0a0` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Avatar/GameObject/dash_ally_booster.prefab` |
| `fx_battle/Avatar/GameObject/dash_ally_sonic_boom.prefab` | `d6612c14d11a5b1439ea634ddfb81b16` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Avatar/GameObject/dash_ally_sonic_boom.prefab` |
| `fx_battle/Avatar/GameObject/dash_enemy_booster.prefab` | `fee82d3cd63917a46b518f0f89c688b3` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Avatar/GameObject/dash_enemy_booster.prefab` |
| `fx_battle/Avatar/GameObject/death_suit.prefab` | `1371ee9ea7013e844a65834eb02e6457` | `_unity_batch/Assets/fx_battle/Avatar/GameObject/death_suit.prefab` |
| `fx_battle/Avatar/GameObject/death_suit_boss.prefab` | `53cf39c44e81f544387ca46b9419c15e` | `_unity_batch/Assets/fx_battle/Avatar/GameObject/death_suit_boss.prefab` |
| `fx_battle/Avatar/GameObject/hp_script_healing_hit.prefab` | `1d388d9dc55255243854bc2fe8ed4b36` | `_unity_batch/Assets/fx_battle/Avatar/GameObject/hp_script_healing_hit.prefab` |
| `fx_battle/Avatar/GameObject/level_up.prefab` | `16543d97af9d96a48a2060ca3a092972` | `_unity_draft/Assets/fx_battle/Avatar/GameObject/level_up.prefab` |
| `fx_battle/Avatar/GameObject/mp_apply.prefab` | `3f9c9f88578932c47b44413093d532a6` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Avatar/GameObject/mp_apply.prefab` |
| `fx_battle/Avatar/GameObject/mp_drop.prefab` | `e672e3e0105e1af49ba12908025d50a3` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Avatar/GameObject/mp_drop.prefab` |
| `fx_battle/Custom/1184_beam_attack_action_purple.prefab` | `59992dd1e1676b842b5c68308329727f` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/1184_beam_attack_action_purple.prefab` |
| `fx_battle/Custom/1184_beam_attack_action_red.prefab` | `89e345895cd8b6b4699e2794ba31b244` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/1184_beam_attack_action_red.prefab` |
| `fx_battle/Custom/1184_beam_attack_hit.prefab` | `d8ddfad6f60becf4c830390bd315cb65` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/1184_beam_attack_hit.prefab` |
| `fx_battle/Custom/424_missile_attack_action.prefab` | `cab10d12d279c9e46be3b6a72397f2eb` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/424_missile_attack_action.prefab` |
| `fx_battle/Custom/424_missile_attack_hit.prefab` | `1c2e0ded7d948bb489f07e638cf6b54b` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/424_missile_attack_hit.prefab` |
| `fx_battle/Custom/424_missile_attack_hit_alt.prefab` | `d3494eaf07c83cb42929f8055e3255f5` | `_unity_batch/Assets/fx_battle/Custom/424_missile_attack_hit_alt.prefab` |
| `fx_battle/Custom/big_fire_explosion.prefab` | `8c4e848f7aa4d5347a77cbd52f0982a2` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/big_fire_explosion.prefab` |
| `fx_battle/Custom/purple_laser_heavy.prefab` | `e6ed7fa0c69878440aae3667dd73b4a5` | `_unity_batch/Assets/fx_battle/Custom/purple_laser_heavy.prefab` |
| `fx_battle/Custom/purple_laser_hit.prefab` | `503cab2e10fdce0449e3d02de00158c4` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Custom/purple_laser_hit.prefab` |
| `fx_battle/Draft/1184_beam_attack_action_draft.prefab` | `1536ddc6f1fb95d4fbfc46fdee75858c` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Draft/1184_beam_attack_action_draft.prefab` |
| `fx_battle/Draft/1184_beam_attack_hit_draft.prefab` | `68804010476abd541b2a687ed0cda588` | `_unity_draft/Assets/fx_battle/Draft/1184_beam_attack_hit_draft.prefab` |
| `fx_battle/Draft/424_missile_attack_action_draft.prefab` | `87e2b253ab0b15243aee581934f0010c` | `_unity_draft/Assets/fx_battle/Draft/424_missile_attack_action_draft.prefab` |
| `fx_battle/Draft/hand_charge_draft.prefab` | `7c30e3e255031604eaff6533c63b3cdb` | `_unity_draft/Assets/fx_battle/Draft/hand_charge_draft.prefab` |
| `fx_battle/Draft/knockback_hit_draft.prefab` | `1543bcf85845c124fbabbb457710ea19` | `_unity_draft/Assets/fx_battle/Draft/knockback_hit_draft.prefab` |
| `fx_battle/Draft/laser_beam_draft.prefab` | `7aa3b63051613be4495600e42294ca59` | `_unity_draft/Assets/fx_battle/Draft/laser_beam_draft.prefab` |
| `fx_battle/Draft/missile_02_draft.prefab` | `0869df69ee3429f439380d3fb11ba247` | `_unity_draft/Assets/fx_battle/Draft/missile_02_draft.prefab` |
| `fx_battle/Draft/purple_laser_draft.prefab` | `5efc69ed5f26b2943b28b744449d3d0d` | `_unity_draft/Assets/fx_battle/Draft/purple_laser_draft.prefab` |
| `fx_battle/Draft/purple_laser_heavy_draft.prefab` | `bf9cc38b8d0a60847aecdd26c54efe7c` | `_unity_draft/Assets/fx_battle/Draft/purple_laser_heavy_draft.prefab` |
| `fx_battle/Mesh/Capsule.obj` | `f9bc3f7a1cab75148aa981cb16e52901` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Mesh/Capsule.obj` |
| `fx_battle/Mesh/Tornado03_B.FBX x0.8 (scaled).asset` | `f4f8464d0a6c95446ade873163196534` | `_unity_batch/Assets/fx_battle/Mesh/Tornado03_B.FBX x0.8 (scaled).asset` |
| `fx_battle/Texture2D/FireBall_01.png` | `9ec46a31ef0c4473a29843b1bcbff8d7` | `_unity_draft/Assets/fx_battle/Texture2D/FireBall_01.png` |
| `fx_battle/Texture2D/Flare_Blue_02.png` | `9533b795b9a124747a67d3e3e8795951` | `sfx_battle_export/ExportedProject/Assets/Texture2D/Flare_Blue_02.png` |
| `fx_battle/Texture2D/Flare_Line_03.png` | `aeb2072bcbd3de44085d086998fd6acf` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Texture2D/Flare_Line_03.png` |
| `fx_battle/Texture2D/Flare_Line_white.png` | `4d1fb586b69a4ea8926e7e616bce81c4` | `_unity_draft/Assets/fx_battle/Texture2D/Flare_Line_white.png` |
| `fx_battle/Texture2D/Flare_spark_01.png` | `87c7f425aff241942accd27f569ef562` | `_unity_batch/Assets/fx_battle/Texture2D/Flare_spark_01.png` |
| `fx_battle/Texture2D/WallofFire001.png` | `a7b7c0efef1ba904fb000b594080a963` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Texture2D/WallofFire001.png` |
| `fx_battle/Texture2D/aw_explosion_03.png` | `b710bde9b5d84f94a9151b14b0b6e8e2` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Texture2D/aw_explosion_03.png` |
| `fx_battle/Texture2D/aw_explosion_05.png` | `f3ec24fcf3515c54ea31582d278a26e0` | `_unity_draft/Assets/fx_battle/Texture2D/aw_explosion_05.png` |
| `fx_battle/Texture2D/levelup_effect_01.png` | `ea3ebc61b5e554945a8f0494387b8dc8` | `sfx_battle_export/ExportedProject/Assets/Texture2D/levelup_effect_01.png` |
| `fx_battle/Texture2D/levelup_effect_02.png` | `40d96ae187744b34c9221323bb2a5e2f` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Texture2D/levelup_effect_02.png` |
| `fx_battle/Texture2D/levelup_effect_04.png` | `361bd9cca3d6a79439e935d7d404ce12` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Texture2D/levelup_effect_04.png` |
| `fx_battle/Texture2D/levelup_text.png` | `2fffd1e95cac2774388124c1f3336306` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Texture2D/levelup_text.png` |
| `fx_battle/Texture2D/max_bullet_fire_04.png` | `d7f6ced593d909f4c983f72c7ca4b6c1` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Texture2D/max_bullet_fire_04.png` |
| `fx_battle/Texture2D/max_particle_02.png` | `ec3a225ca6a2f6a48b1f7a54c2f28f2e` | `_unity_draft/Assets/fx_battle/Texture2D/max_particle_02.png` |
| `fx_battle/Texture2D/missile_02_-CAB-70a450d54ab8087cac90bc1133aa4405-1678383254547824515.png` | `d72a1cb7976262e479f44fd34c10f534` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Texture2D/missile_02_-CAB-70a450d54ab8087cac90bc1133aa4405-1678383254547824515.png` |
| `fx_battle/Texture2D/point_01.png` | `8eff0c91115f49242a0d900e48f80cc8` | `sfx_battle_export/ExportedProject/Assets/Texture2D/point_01.png` |
| `fx_battle/Texture2D/point_02.png` | `d7b027d0795e6a644a438fc94091598f` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Texture2D/point_02.png` |
| `fx_battle/Texture2D/point_03.png` | `6daa14a8ae3551d48b7996099f149359` | `_quarantine_20261031_draft_run2/Assets/fx_battle/Texture2D/point_03.png` |
| `fx_battle/Texture2D/shockwave02_01.png` | `fb674aaab5ab405e9ffe877341c57777` | `_unity_draft/Assets/fx_battle/Texture2D/shockwave02_01.png` |
| `fx_battle/Texture2D/shockwave02_02.png` | `67a4124cef8a4bc79e5fb27cf38f25e0` | `_quarantine_20261031_draft_run1/Assets/fx_battle/Texture2D/shockwave02_02.png` |
| `fx_battle/Texture2D/shockwave07.png` | `c0492243b16b2094696d4c556dbcd705` | `_unity_draft/Assets/fx_battle/Texture2D/shockwave07.png` |
| `fx_battle/Texture2D/color_laser/glowring02_purple.png` | `ede88a9160f8a3949acb382cf1d2c3a2` | `_quarantine_20261117_redtune_copy/Assets/fx_battle/Texture2D/color_laser/glowring02_purple.png` |
| `laser/laser_beam.fbx` | `3ede0d2786e37c248a18e8f800eb5ede` | `_unity_batch/Assets/laser/laser_beam.fbx` |
| `laser/laser_beam.prefab` | `2b388074683384e4ba9c580d4d52cf5a` | `_quarantine_20261117_redtune_copy/Assets/laser/laser_beam.prefab` |
| `laser/laser_beam_orange.prefab` | `02521ae76063f784985b137ccc6a55f1` | `_quarantine_20261117_redtune_copy/Assets/laser/laser_beam_orange.prefab` |
| `laser/laser_beam_purple.prefab` | `bfbbe4f4d5ee7484695482f70f6e2f9d` | `_quarantine_20261117_redtune_copy/Assets/laser/laser_beam_purple.prefab` |
| `MapKit/atlas_kit01.png` | `c5cac6ced1cb62442b24972fbbffcd5d` | `_quarantine_20261031_draft_run2/Assets/MapKit/atlas_kit01.png` |
| `missile/missile_02.fbx` | `9855a3f52a05d3d4bb465239f9999c50` | `_quarantine_20261031_draft_run1/Assets/missile/missile_02.fbx` |
| `missile/missile_02_orig.fbx.bak` | `dd83c7efeed5515429d056eab071e7b6` | `_quarantine_20261031_draft_run2/Assets/missile/missile_02_orig.fbx.bak` |
| `ult_hand/hand_attack.prefab` | `21629725d9b53fa45bbe34c3bfe7a743` | `_unity_draft/Assets/ult_hand/hand_attack.prefab` |
| `ult_hand/hand_charge.prefab` | `a5258f4c180a42c458e86616e8312b8b` | `_unity_draft/Assets/ult_hand/hand_charge.prefab` |

## Restored Retained Ref-Hit Prefabs & Materials (6)
| Asset Path | GUID | Source |
|---|---|---|
| fx_battle\Custom\hit_blue_beam_sparkle.prefab | 33ec1f7d68a776d499539ee0d34db795 | _quarantine_20261121_refhit_run2\Custom\ref_hit\hit_blue_beam_sparkle.prefab |
| fx_battle\Custom\hit_red_laser_sparkle.prefab | f1523472bf83c9445b20f4e12ca7ab50 | _quarantine_20261121_refhit_run2\Custom\ref_hit\hit_red_laser_sparkle.prefab |
| fx_battle\Material\refhit\aw_explosion_03.mat | cef47464e22eb3b4888109e5d5563e7e | _quarantine_20261121_refhit_run2\Material\refhit\aw_explosion_03.mat |
| fx_battle\Material\refhit\max_particle_01.mat | 30b691d142c3af047be6a900c8cba876 | _quarantine_20261121_refhit_run2\Material\refhit\max_particle_01.mat |
| fx_battle\Material\refhit\shockwave02_02.mat | d6d12d25465711b489a415071ea778b0 | _quarantine_20261121_refhit_run2\Material\refhit\shockwave02_02.mat |
| fx_battle\Material\refhit\Flare_Line_white.mat | dc3e9b16ab6fde34087786d6442ecf83 | _quarantine_20261121_refhit_run2\Material\refhit\Flare_Line_white.mat |
