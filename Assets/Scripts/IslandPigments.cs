using UnityEngine;
using static ForestMesh;

// The same pigments are used on a full-size prop, its playable miniature,
// the paper windows and the journal. Weather and the island blossoms supply
// the local colour. Keep brass distinct from the light of a lit wick.
internal static class IslandPigments {
    internal static readonly Color
        Ink=C(0x172d32),Sea=C(0x20444a),Pine=C(0x245d56),
        Enamel=C(0x35796e),Jade=C(0x83bcac),Mist=C(0xc4e0d1),
        Gilt=C(0xe2b771),Brass=C(0xc68b4d),Patina=C(0x985e36),
        Heartwood=C(0x754130),Bark=C(0x472d28),Cinnabar=C(0xb14c34),
        Braid=C(0xca5434),Paper=C(0xf4e5c6),Rice=C(0xffefd4),
        Wick=C(0xffdb91),Blush=C(0xdf9383),Blue=C(0x345e78);

    internal static int Blossom(int island)=>island switch {
        0=>0x99d9d2, 1=>0xf1bd76, 2=>0xf39b69, 3=>0xf5b1bd,
        4=>0xffdc8b, 5=>0xa5bce6, _=>0xaed8aa
    };
}
