# Compatibility inventory

**Implemented protocol coverage; untested hardware is not certified.**

Local hardware verification: `1D57:FA60` mouse battery reports work (model 0x10 uses
10-percent steps). G435 `046D:0ACB` returned 3723 mV, approximately 39%; the live
Core Audio meter and quiet gate also work.
Bluetooth, standard HID and the other USB models need community hardware testing.

## Native and standard readers

- Xenta/Attack Shark `1D57` passive `03 MM 40 ST NN` mouse reports.
- Logitech G435 `046D:0ACB`, audio-gated USB bridge (estimated percentage).
- Bluetooth Classic / LE: Windows battery property plus WinRT connection/type data.
  Requires an existing Windows pairing and battery reporting by the device/driver.
- Standard HID Battery Strength (page 6, usage 0x20) and State of Charge
  (page 0x85, usage 0x64/0x65) feature reports, logical range 0..100 or 0..255.
  Mouse/headset must also be identifiable from HID collection or product name.

## HaloBattery: 75 enabled provider modules

Upstream commit: `3c2a07260ee0946879dbf4851939506ee20ef72f` (MIT).
Descriptions below are extracted from the pinned provider source. Specific product IDs,
firmware restrictions, evidence and known limitations are in the linked Python file.
No keyboard, phone or gamepad status is displayed by this frontend.

| Module | Upstream scope |
| --- | --- |
| [ajazz](backend/providers/ajazz.py) | Diagnostic-only AJ159 reader: Aiacos/ajazz-control-center 03a29f7a90dd32057ca7cd0d6e6fa8f13d5400f3, src/devices/mouse/src/aj_series.cpp L225-264,290-312; owner #289 test4 95ac6df038f1ec3d27653c89be0d2fdfc43d... |
| [alienware](backend/providers/alienware.py) | Alienware Pro Wireless Gaming Keyboard over its 2.4 GHz receiver (#287). |
| [am_infinity](backend/providers/am_infinity.py) | Angry Miao AM Infinity 8K on its 2.4 GHz receiver/basetta (3151:5007). |
| [areson](backend/providers/areson.py) | Redragon Areson/CompX mice (vendor 25A7). |
| [arbiter](backend/providers/arbiter.py) | Arbiter Studio Akitsu wireless mice (vendor 373E). |
| [astro](backend/providers/astro.py) | Astro A50 Gen 5 base station (Logitech 046d:0b1c) over USB/HID, without G HUB. |
| [asus](backend/providers/asus.py) | ASUS ROG / TUF wireless mice, on their 2.4 GHz receiver or on the cable, and ROG mice and keyboards on the ROG OMNI receiver. |
| [atk_nearlink](backend/providers/atk_nearlink.py) | ATK X1 Ultimate and other X1 Nearlink mice, read straight from their receiver. |
| [attackshark_r11](backend/providers/attackshark_r11.py) | Attack Shark R11 Ultra on its CompX 8K receiver (3554:fb44). |
| [attackshark_r5](backend/providers/attackshark_r5.py) | Attack Shark R5 Ultra on its 2.4 GHz receiver (373E:0047). |
| [audeze](backend/providers/audeze.py) | Audeze Maxwell headsets (0x3329): the USB wireless dongle and the USB cable. |
| [barracuda](backend/providers/barracuda.py) | Razer Barracuda Pro (2.4 GHz, receiver 1532:053a): the "PA" protocol. |
| [barracuda_x](backend/providers/barracuda_x.py) | Razer Barracuda X (2022) over its 2.4 GHz dongle (#287 follow-up, #332/#264 family). |
| [blackshark_mtk](backend/providers/blackshark_mtk.py) | Razer BlackShark V2 HyperSpeed on its receiver or USB-C cable (#85, #86). |
| [blackshark_v3x](backend/providers/blackshark_v3x.py) | Razer BlackShark V3 X HyperSpeed on its 2.4 GHz receiver (1532:057d, #280) or USB cable (1532:057c). |
| [coolermaster](backend/providers/coolermaster.py) | Cooler Master MM712 / MM731 wireless mice (vendor 2516). |
| [corsair](backend/providers/corsair.py) | Corsair wireless receivers (Void v2 Wireless and its siblings) over USB/HID, without iCUE. |
| [dareu](backend/providers/dareu.py) | DAREU A950 on its Compx 2.4 GHz receiver, over USB/HID, without vendor software. |
| [darmoshark](backend/providers/darmoshark.py) | Darmoshark (MOJI) 2.4 GHz receiver battery read (#430). |
| [endgame_we](backend/providers/endgame_we.py) | XM2we receiver battery reader (3367:1961), not the newer XM2w protocol. |
| [endgame_4k](backend/providers/endgame_4k.py) | Held XM2w 4k/v2 reader; explicit local testing only. |
| [eweadn](backend/providers/eweadn.py) | EWEADN / 前行者 mice on their 2.4 GHz receiver (S9, M156). |
| [eweadn_ydx](backend/providers/eweadn_ydx.py) | EWEADN X23 Pro, 2.4 GHz receiver 04F3:026F (YDX protocol). |
| [fantech](backend/providers/fantech.py) | Fantech Helios Go XD5 (25A7:FA7B / FA7C) and the Redragon Invader Pro (25A7:FA7E). |
| [finalmouse](backend/providers/finalmouse.py) | Finalmouse UltralightX (ULX), on its 2.4 GHz dongle (361D:0100). |
| [fractal](backend/providers/fractal.py) | Fractal Design Scape headset (vendor 36BC), receiver 0001 or cable 2001. |
| [glorious](backend/providers/glorious.py) | Glorious Model O / O- / D / D- Wireless over their 2.4 GHz receivers (#281, #221). |
| [gwolves](backend/providers/gwolves.py) | G-Wolves wireless mice on the shared 8K receiver (33E4:3854), on a model's own receiver, or on the cable. |
| [hyperx](backend/providers/hyperx.py) | HyperX Cloud II Wireless over USB/HID, without NGENUITY. |
| [hyperx_alpha2](backend/providers/hyperx_alpha2.py) | HyperX Cloud Alpha 2 over its 2.4 GHz station, without NGENUITY. |
| [hyperx_alpha_wireless](backend/providers/hyperx_alpha_wireless.py) | HyperX Cloud Alpha Wireless over its 2.4 GHz dongle, without NGENUITY. |
| [hyperx_cloud3](backend/providers/hyperx_cloud3.py) | HyperX Cloud III Wireless over USB/HID, without NGENUITY. |
| [hyperx_cloud3s](backend/providers/hyperx_cloud3s.py) | HyperX Cloud III S Wireless over its USB dongle, without NGENUITY. |
| [hyperx_cloud_core](backend/providers/hyperx_cloud_core.py) | HyperX Cloud Core Wireless over its 2.4 GHz dongle, without NGENUITY. |
| [hyperx_cloud_flight](backend/providers/hyperx_cloud_flight.py) | HyperX Cloud Flight Wireless over its 2.4 GHz receiver. |
| [hyperx_ngenuity](backend/providers/hyperx_ngenuity.py) | HyperX Pulsefire mice on the NGENUITY "universal" HID protocol (#304). |
| [inphic](backend/providers/inphic.py) | Inphic In9 Pro (shown as 'Inphic KP 8K') over its 2.4 GHz dongle, without INPHIC HUB. |
| [io_aurora](backend/providers/io_aurora.py) | IO Aurora over its 2.4 GHz receiver (3554:fb08) or its cable (3554:fb09). |
| [irocks](backend/providers/irocks.py) | iRocks M31R over its 2.4 GHz receiver and its cable (#309). |
| [jabra](backend/providers/jabra.py) | Jabra headsets behind a Jabra Link 380 Bluetooth dongle, without Jabra Direct. |
| [jbl](backend/providers/jbl.py) | JBL Quantum 910 Wireless over USB/HID, without JBL QuantumENGINE. |
| [jbl_hidv3](backend/providers/jbl_hidv3.py) | JBL Quantum "HIDV3" headsets (Quantum 520/650/850/950 and X variants). |
| [jbl_quantum350](backend/providers/jbl_quantum350.py) | JBL Quantum 350 Wireless on its 2.4 GHz receiver (0ecb:206b), without QuantumENGINE. |
| [keychron](backend/providers/keychron.py) | Keychron wireless devices over their receiver (Ultra-Link 8K) or cable, without Keychron's own software. |
| [kraken_v4](backend/providers/kraken_v4.py) | Razer Kraken V4 on its 2.4 GHz receiver (1532:056C) or USB-C cable (1532:056B). |
| [lamzu](backend/providers/lamzu.py) | LAMZU Maya X on its 8K dongle (373E:001E) or on the cable (373E:001C). |
| [lamzu_sw](backend/providers/lamzu_sw.py) | LAMZU Tachi Aurora battery exchange; held from normal release polling. |
| [logitech](backend/providers/logitech.py) | Logitech wireless mice, keyboards and headsets over HID++ 2.0. Works alongside G HUB. |
| [logitech_centurion](backend/providers/logitech_centurion.py) | Logitech G PRO X 2 LIGHTSPEED headset (046D:0AF7) over its receiver, without G HUB. |
| [logitech_g325](backend/providers/logitech_g325.py) | Logitech G325 LIGHTSPEED over its vendor 0x50/0x23 report (#232). |
| [machenike](backend/providers/machenike.py) | Machenike L7 Arctic / L7 Mix (vendor 248A). |
| [mchose](backend/providers/mchose.py) | MCHOSE wireless mice on the 2.4 GHz receiver (M7 Ultra 5253:1020 confirmed on hardware). |
| [mchose_v9](backend/providers/mchose_v9.py) | MCHOSE V9 Pro headset (291D:385D) over the 2.4 GHz receiver or the USB cable, without M HUB. |
| [moondrop](backend/providers/moondrop.py) | MOONDROP GM01 Pro wireless headset (35D8:0133, WalkPlay). |
| [msi](backend/providers/msi.py) | MSI wireless mice and keyboards (vendor 0DB0). |
| [ninjutso_sprime](backend/providers/ninjutso_sprime.py) | Ninjutso Sora V2 and Sprime PM1 (Nordic vendor 1915). |
| [ninjutso_sora_v3](backend/providers/ninjutso_sora_v3.py) | Ninjutso Sora V3 on its receiver (093a:eb02) or cable (093a:e010), #462. |
| [nzxt](backend/providers/nzxt.py) | NZXT Lift Elite Wireless over its dongle (1e71:2101), without NZXT CAM. |
| [plantronics](backend/providers/plantronics.py) | Plantronics / Poly headsets behind the BT600 USB adapter (Voyager 8200 UC). |
| [pulsar](backend/providers/pulsar.py) | Pulsar, ATK, VXE, Hitscan and Redragon wireless mice over USB/HID, without software. |
| [rapoo](backend/providers/rapoo.py) | Rapoo gaming devices that push their battery by themselves. |
| [razer](backend/providers/razer.py) | Razer devices (headsets, mice, keyboards with a wireless receiver). |
| [redsquare](backend/providers/redsquare.py) | Red Square Alumix TKL (RSQ-20055) on its 2.4 GHz receiver (342D:E411), #460. |
| [royuan](backend/providers/royuan.py) | ROYUAN 2.4 GHz keyboard receivers (`3151:4011`). |
| [skullcandy](backend/providers/skullcandy.py) | Skullcandy headsets on their 2.4 GHz dongles (#104): Airoha's RACE protocol. |
| [sony_inzone](backend/providers/sony_inzone.py) | sony_inzone |
| [sony_h9ii](backend/providers/sony_h9ii.py) | Sony INZONE H9 II receiver: read-only HID audio status, not H9 serial. |
| [steelseries](backend/providers/steelseries.py) | SteelSeries wireless headsets (Arctis Nova 7 and Nova 5 families), directly over USB/HID, without SteelSeries GG. Works alongside GG. |
| [steelseries_elite](backend/providers/steelseries_elite.py) | SteelSeries Arctis Nova Elite (base station 1038:2244), without SteelSeries GG. |
| [turtlebeach](backend/providers/turtlebeach.py) | Turtle Beach Stealth Pro II (10f5:229b): the wireless transmitter, which is also the dock. |
| [urx](backend/providers/urx.py) | URX Core75 on its 2.4 GHz dongle (36b0:3002), #245. |
| [vaxee](backend/providers/vaxee.py) | VAXEE wireless mice (3057:..., vendor collection 0xFF05), without VAXEE Control Center. |
| [wlmouse](backend/providers/wlmouse.py) | WLmouse mice (Beast X, Beast X Max, Beast X Mini Pro; 8K and 1K receivers). |
| [wraith](backend/providers/wraith.py) | Wraith W1 / W1 Freestyle (PixArt ids 093A:522C receiver, 622C cable). |
| [zowie](backend/providers/zowie.py) | BenQ ZOWIE wireless mice (vendor 04A5). |

## HeadsetControl 4.3.0 USB battery support

Only rows marked with battery support on All/Windows in the exact 4.3.0 source
README are listed. Receiver revisions can have different support.

| Device family | Upstream platform |
| --- | --- |
| Logitech ASTRO A50 Gen 4 | All |
| Logitech ASTRO A50 Gen 5 | All |
| Logitech G522 LIGHTSPEED | All |
| Logitech G533 | All |
| Logitech G535 | All |
| Logitech G633/G635/G733/G933/G935 | All |
| Logitech G930 | All |
| Logitech G PRO X 2 LIGHTSPEED | All |
| Logitech G PRO X 3 LIGHTSPEED | All |
| Logitech G PRO Series | All |
| Corsair Headset Device | All |
| Corsair Wireless V2 Headset Device | All |
| Corsair Virtuoso XT/SE | All |
| SteelSeries Arctis (1/7X/7P) Wireless | All |
| SteelSeries Arctis (7/Pro) | All |
| SteelSeries Arctis 9 | All |
| SteelSeries Arctis Pro Wireless | All |
| SteelSeries Arctis Nova (5/5X) | All |
| SteelSeries Arctis Nova 7 | All |
| SteelSeries Arctis Nova 7P | All |
| SteelSeries Arctis 7+ | All |
| SteelSeries Arctis Nova Pro Wireless | All |
| SteelSeries Arctis Nova 3P Wireless | All |
| SteelSeries Arctis GameBuds | All |
| HyperX Cloud Alpha Wireless | All |
| HyperX Cloud Flight Wireless | All |
| HyperX Cloud II Wireless | All |
| HyperX Cloud II Wireless (Kingston) | All |
| Audeze Maxwell | All |
| Audeze Maxwell 2 | All |
| Lenovo Wireless VoIP Headset | All |
| Sony INZONE Buds | All |
| Sony INZONE H5 | All |
| Sony INZONE H9 II | All |
| Sony PULSE 3D | All |
| Razer BlackShark V2 Pro (PlayStation) | All |
| HeadsetControl Test device | All |
