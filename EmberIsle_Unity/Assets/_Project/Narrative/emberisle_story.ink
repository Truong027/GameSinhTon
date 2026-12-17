// EMBERISLE — 3-Act Branching Island Narrative (inkle/ink syntax)

=== castaway_journal_1 ===
#speaker: Washed-Ashore Journal (Act I)
Day 4 since the hull split on the reef. The tide brings wood and flint, yet something watches from the pine ridge the moment dusk settles.
Keep a torch lit. The Shadow Stalkers recoil from bright embers—unless a Blood Moon turns the sky crimson every third night.
* [Read the margin note about nutrition] -> journal_nutrition_tip
* [Pocket the journal and scout the beach] -> journal_close_reward

=== journal_nutrition_tip ===
#speaker: Washed-Ashore Journal
"Do not live on berries alone. Sear wild boar meat over a campfire grill—just pull it off before it chars—and pair three distinct foods for strength."
* [Follow the map sketch toward the ruins] -> journal_close_reward

=== journal_close_reward ===
#speaker: Survivor Note
You tuck the weathered map into your pack and spot useful tinder nearby.
#grant_item: StickBundle:2
-> END

=== coastal_radio_log ===
#speaker: Rusted Beacon Transceiver (Act II)
Static crackles through salt-corroded copper: "...if anyone hears EmberIsle Relay 09, bring a working Radio Battery to the Ancient Conduit or signal at dawn..."
* [Check the battery housing specs] -> radio_specs
* [Mark the relay frequency and step back] -> END

=== radio_specs ===
#speaker: Beacon Schematic
The transceiver accepts a yellow-steel Radio Battery salvaged from the highland wreck, or can be bridged with an Ancient Shard at the stone monolith.
#grant_item: WoodArrow:4
-> END

=== shipwreck_captains_log ===
#speaker: Captain's Waterlogged Log (Shipwreck Reef)
"The Sea-Ember struck the eastern shoals before dawn. Our salvage crates washed onto the sandbar—and the radio cell fell near the Signal Cliffs relay tower to the north."
* [Salvage a forged iron bar from the locker] -> shipwreck_salvage_reward
* [Close the logbook and keep exploring] -> END

=== shipwreck_salvage_reward ===
#speaker: Salvage Note
You pry loose an intact bar of shipwright's iron from the rusted chest.
#grant_item: IronIngot:1
-> END

=== caldera_tablet_lore ===
#speaker: Scorched Basalt Tablet (Ashen Caldera)
"When the Blood Moon rises over the caldera rim, ignite the ancient stone braziers with timber or torchlight. Their sacred embers carve a sanctuary through the stalking dark."
* [Gather luminescent fungi growing along the warm stone] -> caldera_fungus_reward
* [Step toward the Ancient Conduit] -> END

=== caldera_fungus_reward ===
#speaker: Explorer Note
You harvest two glowing mushrooms thriving beside the volcanic vent.
#grant_item: GlowMushroom:2
-> END

=== ancient_conduit_gate ===
#speaker: Ancient Conduit Obelisk (Act III)
Teal runes pulse beneath moss-covered basalt. This monolith anchors the mist—and the Shadow Stalkers—to EmberIsle.
* [Insert Radio Battery to broadcast an SOS flare] -> ending_flare_rescue
* [Attune an Ancient Shard to awaken the Conduit] -> ending_conduit_awakening
* [Swear to master EmberIsle and reject rescue] -> ending_island_sovereign
* [Step back and prepare more supplies] -> END

=== ending_flare_rescue ===
#speaker: ENDING I — DAWN RESCUE
#ending: ending_flare_rescue
#grant_item: HerbBandage:1
The Radio Battery surges into the relay spire. A golden flare arcs high above the Blood Moon mist—by first light, a rescue seaplane banks over the cove.
-> END

=== ending_conduit_awakening ===
#speaker: ENDING II — EMBER AWAKENING
#ending: ending_conduit_awakening
#grant_item: AncientShard:1
The Ancient Shard locks into the basalt socket. A warm aurora sweeps across the pines, banishing the Shadow Stalkers forever as the island blooms anew.
-> END

=== ending_island_sovereign ===
#speaker: ENDING III — SOVEREIGN OF THE ISLE
#ending: ending_island_sovereign
You shatter the SOS relay and claim the hearth. With forge, crop plot, and spear at your command, EmberIsle is no longer a prison—it is your kingdom.
-> END
