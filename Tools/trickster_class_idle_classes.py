"""Per-class settings of the Trickster modular idle of the other classes (29/11/2026; Tools/build-class-trickster-modular-skin.py).

User 29/11: MALE warrior / archer / mechanic, FEMALE wizard / assassin / cleric; all share the Warrior head master; hair is a per-GENDER Paper
Doll set (stand-in until it lands: the Warrior hair). Fighter is not in HeroSelectScreen.PickerClasses nor in the Trickster lineup: skipped.

Each class: ChatGPT sources in Assets/ArtLibrary/classes/<class>/trickster-modular/src/ (chats in docs/pending-tasks.md):
  down    one figure, Dir8 0
  left4   3/4 front L, side L, 3/4 back L, back  -> Dir8 7, 6, 5, 4
  right3  3/4 front R, side R, 3/4 back R        -> Dir8 1, 2, 3
  gear    the weapon / offhand strip (trickster_class_idle_gear)
hairRamp: the lineup design's hair colour (deep, shadow, base, light, line) used as the class default dye of the shared grey hair.
29/11 class DEFAULT LOOK like trickster-lineup-chatgpt-2.png (user: "mấy cái mắt dị hợm quá"): eye = class.json eyeRamps index written as the
iris colour of EVERY face of the class (eye colour -1 = "the face's own" = the class colour), hair = the gender hair style shown as style 0
(class.json defaultHair; HeroLayeredSet rotates the gender list), hairColor = palettes.json index a new character starts with (creation screen).
Eye palette: 0 Sapphire Blue, 1 Ruby Red, 2 Emerald Green, 4 Amethyst Purple. Female hair: 1 High Ponytail, 2 Twin Tails, 3 Long Waves.
"""

CLASSES = {
    "wizard": dict(gender="female", key="green", down="wizard-bald-down-chatgpt-2.png", left4="wizard-bald-left4-chatgpt-1.png",
                   right3="wizard-bald-right3-chatgpt-2.png", hairRamp="#6A44A8,#8C64CC,#B48CE8,#E8D2FF,#3A2266",
                   eye=4, defaultHair=2, hairColor=6),
    "assassin": dict(gender="female", key="green", down="assassin-bald-down-chatgpt-2.png", left4="assassin-bald-left4-chatgpt-1.png",
                     right3="assassin-bald-right3-chatgpt-1.png", hairRamp="#B83A6C,#E05A8C,#F584AC,#FFC6D8,#6A1A3C",
                     eye=1, defaultHair=1, hairColor=7),
    "mechanic": dict(gender="male", key="magenta", down="mechanic-bald-down-chatgpt-2.png", left4="mechanic-bald-left4-chatgpt-1.png",
                     right3="mechanic-bald-right3-chatgpt-1.png", hairRamp="#8E8CA2,#B8B7C8,#DCDCE6,#FFFFFF,#4A4658",
                     eye=0, defaultHair=0, hairColor=3),
    "cleric": dict(gender="female", key="magenta", down="cleric-bald-down-chatgpt-1.png", left4="cleric-bald-left4-chatgpt-2.png",
                   right3="cleric-bald-right3-chatgpt-2.png", hairRamp="#D49A52,#EDBE74,#FAD898,#FFF0C8,#7A4E22",
                   eye=0, defaultHair=3, hairColor=2),
    "archer": dict(gender="male", key="magenta", down="archer-bald-down-chatgpt-2.png", left4="archer-bald-left4-chatgpt-1.png",
                   right3="archer-bald-right3-chatgpt-1.png", hairRamp="#506228,#6E8238,#8FA04E,#BCC878,#2A3618",
                   eye=2, defaultHair=0, hairColor=9),  # 9 forest olive (lineup 2)
}
LEFT4_DIRS = (7, 6, 5, 4)
RIGHT3_DIRS = (1, 2, 3)
