using System;
using System.Collections.Generic;

namespace WordPuzzle
{
    internal static class TrailExpansion
    {
        internal const int FirstLevelIndex = 100;
        private const int LevelsPerTheme = 20;
        private const int TargetsPerLevel = 12;

        private sealed class Route
        {
            internal readonly string Name, Vietnamese, Stamp, StampVi, Artwork;
            internal readonly (string theme, string vietnamese, string bank)[] Themes;

            internal Route(string name, string vietnamese, string stamp, string stampVi, string artwork,
                params (string theme, string vietnamese, string bank)[] themes)
            {
                Name = name;
                Vietnamese = vietnamese;
                Stamp = stamp;
                StampVi = stampVi;
                Artwork = artwork;
                Themes = themes;
            }
        }

        private static readonly Route[] Routes =
        {
            new("Switzerland", "Thụy Sĩ", "Alpine Mirror", "Gương hồ Alps", "switzerland",
                ("Alpine meadows", "Đồng cỏ Alps", "EDELWEISS GENTIAN ARNICA CLOVER PRIMROSE ROSETTE FLOWER MEADOW GRASS MARMOT IBEX GRAVEL STREAM GRANITE HEATHER PASTURE THISTLE BLOSSOM"),
                ("Mountain railways", "Đường sắt miền núi", "RAILWAY FUNICULAR GONDOLA TRAMWAY TRESTLE TUNNEL VIADUCT CAROUSEL STEEL PLATFORM SWITCH TRACKSIDE CABIN TERMINAL WINCH CABLE STATION TICKET"),
                ("Glacier valleys", "Thung lũng băng hà", "GLACIER CREVASSE MORAINE CIRQUE DRUMLIN BOULDER GORGE WATERFALL MELTWATER OUTWASH ICEFIELD VALLEY SUMMIT RIDGE TRAVERSE AVALANCHE SNOWLINE TALUS")),

            new("Egypt", "Ai Cập", "Nile Sail", "Cánh buồm sông Nile", "egypt",
                ("Sailing the Nile", "Xuôi dòng Nile", "FELUCCA CURRENT OARLOCK MOORING ANCHOR BARGE SAILCLOTH RIGGING SANDSPIT RIVERBANK SEDIMENT CORACLE ESTUARY FLOODPLAIN RUDDER TILLER WHARF REEDS"),
                ("Desert archaeology", "Khảo cổ sa mạc", "OBELISK PYRAMID SCARAB CARTOUCHE PAPYRUS SARCOPHAGUS NECROPOLIS MASTABA EXCAVATION RELIEF STELA MUMMY TEMPLE SPHINX PYLON ARTIFACT LIMESTONE SANDSTONE"),
                ("Oasis gardens", "Vườn ốc đảo", "DATEPALM TAMARISK CISTERN IRRIGATION SPRING DUNES SHADE CANOPY ORCHARD HARVEST FIGTREE WATERWHEEL WELLHEAD REEDBED TERRACE HORIZON POMEGRANATE BASKET")),

            new("Italy", "Ý", "Dolomite Dawn", "Bình minh Dolomites", "italy",
                ("Dolomite trails", "Đường mòn Dolomites", "DOLOMITE CRAG GLACIER MEADOW CHALET CAIRN HIKING RIDGE CABLEWAY LIMESTONE SCREE AVALANCHE PINNACLE HORIZON WAYMARK BOOTS COMPASS TREKKING"),
                ("Italian kitchens", "Bếp Ý", "RISOTTO GNOCCHI FOCACCIA POLENTA GELATO RAVIOLI RICOTTA BASIL OREGANO OLIVE ESPRESSO PARMESAN MOZZARELLA PEPPERONI FARFALLE LASAGNA TIRAMISU CANNOLI"),
                ("Hill towns", "Phố trên đồi", "CAMPANILE PIAZZA LOGGIA PORTICO TERRACOTTA BELLTOWER BALCONY MASONRY CISTERN COBBLES DOME FRESCO NAVE ARCHWAY PALAZZO MOSAIC VILLA FOUNTAIN")),

            new("Indonesia", "Indonesia", "Terrace Steps", "Bậc thang Bali", "indonesia",
                ("Bali rice terraces", "Ruộng bậc thang Bali", "SUBAK PADDY TERRACE BUND CHANNEL IRRIGATION SEEDLING HARVEST THRESHER HUSK GRANARY PLOUGH SPROUT SICKLE FLOODGATE AQUEDUCT PALM FURROW"),
                ("Island volcanoes", "Núi lửa trên đảo", "CALDERA BASALT TEPHRA SCORIA FUMAROLE CINDER MAGMA CRATER LAPILLI PUMICE OBSIDIAN MONSOON HOTSPRING SULFUR VOLCANISM SEISMIC PLUME TREMOR"),
                ("Rainforest canopy", "Tán rừng nhiệt đới", "ORANGUTAN GIBBON HORNBILL MACAQUE RAFFLESIA EPIPHYTE LICHEN LIANA FIGTREE PALM RATTAN MANGROVE ORCHID STRATUM BANYAN LORIKEET NECTAR POLLINATOR")),

            new("Turkey", "Thổ Nhĩ Kỳ", "Sky Above Stone", "Bầu trời trên thung đá", "turkey",
                ("Cappadocia", "Cappadocia", "BALLOON GONDOLA BASALT TUFF PINNACLE COLUMN EROSION HORIZON CARAVAN VALLEY GROTTO CREVICE PIGEON CAVERN PILLAR SANDSTONE SCARP FRESCO"),
                ("Bazaar workshops", "Xưởng thủ công trong chợ", "KILIM CARPET TASSELS LOOM WEAVING BRAID EMBROIDERY COPPERSMITH HAMMER ANVIL JEWELRY MOSAIC CERAMIC GLAZE LACQUER LEATHER BROCADE SPINDLE"),
                ("Aegean coast", "Bờ biển Aegea", "INLET PENINSULA MARINA ANCHOR GULET SAILCLOTH WAVECREST OLIVE COVE HEADLAND WHARF BREAKWATER MACKEREL LANTERN ESTUARY JETTY QUAYSIDE SEABREEZE")),

            new("Spain", "Tây Ban Nha", "Andalusian Arch", "Vòm đá Andalusia", "spain",
                ("Andalusian courtyards", "Sân vườn Andalusia", "COURTYARD ALCAZAR COLONNADE ARCHWAY FOUNTAIN ORANGE BALCONY MOSAIC TERRACE CYPRESS LATTICE PERGOLA JASMINE ALCOVE TILEWORK BASIN LIMEWASH COBBLES"),
                ("Olive country", "Xứ sở ô liu", "OLIVE CULTIVAR ORCHARD HARVEST BRINE CRUSHER PRESS GROVE PRUNING BASKET TRUNK BRANCH FRUIT PICKER EXTRACTION RAKING MILLSTONE HARVESTER"),
                ("Atlantic cliffs", "Vách đá Đại Tây Dương", "BREAKERS TIDEPOOL CLIFFTOP LIGHTHOUSE CORMORANT SANDPIPER KELP MIST SURF SHOAL PEAT HEATHER COVE HEADLAND FOAM UPLAND SEABIRD GRANITE")),

            new("Nepal", "Nepal", "Annapurna Path", "Đường mòn Annapurna", "nepal",
                ("Himalayan trekking", "Đi bộ đường dài Himalaya", "ALTITUDE BIVOUAC CARABINER CRAMPONS HEADLAMP RUCKSACK SWITCHBACK TREKKING RIDGELINE WAYPOINT SHELTER HIKING STOVETOP THERMOS GAITERS WATERPROOF CANTEEN COMPASS"),
                ("Highland forests", "Rừng vùng cao", "RHODODENDRON MAGNOLIA JUNIPER BIRCH FIRWOOD LICHEN MOSS THICKET HEMLOCK BAMBOO ORCHID LEAFLET SAPLING GROUSE PHEASANT GORAL PANDA CANOPY"),
                ("Summits and snow", "Đỉnh núi và tuyết", "ANNAPURNA HIMALAYA MONSOON ELEVATION SUMMIT CIRQUE SLOPE SNOWLINE WHITEOUT SNOWPACK ICEFALL CREVASSE VALLEY OUTWASH AVALANCHE GLACIER TALUS ICEPICK")),

            new("Finland", "Phần Lan", "Quiet Lakeland", "Miền hồ tĩnh lặng", "finland",
                ("Cabin at the lake", "Nhà gỗ bên hồ", "LAKELAND LOGCABIN SAUNA HEARTH ROWBOAT JETTY BIRCH PINE FIREWOOD LANTERN QUILT LAKESHORE EMBERS KINDLING CHIMNEY DOCK KETTLE RAINWATER"),
                ("Forest berries", "Quả mọng trong rừng", "BILBERRY LINGONBERRY CLOUDBERRY CRANBERRY JUNIPER MUSHROOM CHANTERELLE SPRUCE NEEDLES LICHEN SPORE SAPLING BASKET PEATLAND BOGWOOD SEDGE HEATHER FERN"),
                ("Northern winter", "Mùa đông phương Bắc", "AURORA SNOWSHOE FROST BEANIE MITTENS PARKA REINDEER SLEDGE SKATING POLAR NIGHTFALL ICEFISHING HEADLAMP GAITER WINDBREAK THERMAL FLEECE TWILIGHT")),

            new("Madagascar", "Madagascar", "Baobab Avenue", "Đại lộ bao báp", "madagascar",
                ("Baobab country", "Vùng cây bao báp", "BAOBAB TREEHOLLOW SEEDPOD WOODLAND SAPLING SHRUB SUCCULENT ROOTSTOCK THORNS ADANSONIA PETIOLE SEEDLING HEARTWOOD BARK DUSTY HORIZON SUNSET LATERITE"),
                ("Island wildlife", "Động vật đảo", "LEMUR INDRI SIFAKA AYEAYE FOSSA TENREC COUCOUA VANGA GECKO BOA CHAMELEON TORTOISE MONGOOSE MANTELLA MOTH SUNBIRD KINGFISHER FRUITBAT"),
                ("Limestone pinnacles", "Đỉnh đá vôi", "TSINGY KARST PINNACLE RAVINE ESCARPMENT CREVICE CAVERN LEDGE BRIDGE GORGE LIMESTONE FRACTURE SINKHOLE EROSION OUTCROP STALAGMITE GROTTO SCREE")),

            new("South Africa", "Nam Phi", "Cape Horizon", "Chân trời xứ Cape", "south-africa",
                ("Cape wildflowers", "Hoa dại xứ Cape", "FYNBOS PROTEA ERICA RESTIO PELARGONIUM GLADIOLUS FREESIA IRIS ROOIBOS NECTAR POLLEN BUDS STEMS DUNES SEEDPOD HEATHER EVERGREEN FLOWERING"),
                ("Table Mountain", "Núi Bàn", "SANDSTONE PLATEAU OVERHANG ESCARPMENT GORGE HORIZON CLOUDSCAPE CABLEWAY TRAMWAY HIKING RIDGELINE LOOKOUT BUTTRESS BOULDER SCREE FOOTPATH SUMMIT STREAM"),
                ("Coastal wildlife", "Động vật ven biển", "PENGUIN GANNET CORMORANT GULL DOLPHIN SEALION OCTOPUS ANEMONE MUSSEL KELP LIMPET BARNACLE PETREL PLOVER WHEATEAR PORPOISE SHARK WHALE")),

            new("Mexico", "Mexico", "Cenote Light", "Ánh sáng hang nước", "mexico",
                ("Yucatan cenotes", "Hang nước Yucatán", "CENOTE KARST LIMESTONE SINKHOLE CAVERN GROTTO STALACTITE DRIPSTONE FRESHWATER CAVING CHAMBER AQUIFER SEDIMENT CALCITE CATFISH SEDGES ROOTS TORCHLIGHT"),
                ("Mexican kitchen", "Ẩm thực Mexico", "TORTILLA TAMALES AVOCADO POZOLE CHIPOTLE JALAPENO CILANTRO ANCHO POBLANO OREGANO VANILLA CACAO MASA AGAVE CHURROS MARIGOLD SALSA TOMATILLO"),
                ("Jungle archaeology", "Khảo cổ giữa rừng", "PALENQUE UXMAL PYRAMID STELA RELIEF FRESCO INSCRIPTION JADE OBSIDIAN CERAMIC CHROMATIC STAIRWAY TERRACE TEMPLE CISTERN EXCAVATION LINTEL MASONRY")),

            new("Brazil", "Brazil", "Pantanal Bend", "Khúc sông Pantanal", "brazil",
                ("Pantanal wetlands", "Đất ngập nước Pantanal", "PANTANAL FLOODPLAIN LAGOON MEANDER MARSH SEDGE REEDFROG JABIRU IBIS HERON ANHINGA CAPYBARA CAIMAN ANACONDA PIRANHA TAPIR JACANA SPOONBILL"),
                ("Amazon botany", "Thực vật Amazon", "KAPOK BROMELIAD EPIPHYTE LIANA CANOPY ORCHID FERNWOOD UNDERSTORY CECROPIA ACAI CUPUACU CACAO RUBBERWOOD SAPLING POLLEN LEAFLET STRATUM NECTAR"),
                ("Atlantic coast", "Bờ biển Đại Tây Dương", "RESTINGA MANGROVE ESTUARY BARRIER REEFLINE SEAGRASS SANDSPIT TIDEMARK DUNE SHOREBIRD CURRENTS ROCKPOOL PROMONTORY BAYVIEW WAVELET PENINSULA COVE PLANKTON")),

            new("Argentina", "Argentina", "Patagonia Glow", "Sắc trời Patagonia", "argentina",
                ("Patagonian peaks", "Đỉnh núi Patagonia", "PATAGONIA CHALTEN PINNACLE GRANITE GLACIER CREVASSE TERMINUS LENGA MORAINE SUMMIT RIDGELINE FOOTHILL SCREE CRAMPONS ELEVATION SNOWLINE TRAVERSE ICEFIELD"),
                ("Pampas wildlife", "Động vật đồng cỏ Pampas", "RHEA CARACARA MARA ARMADILLO GUANACO PUMA VIZCACHA COYPU GRASSLAND PRAIRIE THICKET SEDGE BUNCHGRASS FALCON HARRIER TINAMOU OWLET STORK"),
                ("Patagonian coast", "Bờ biển Patagonia", "PENGUIN CORMORANT PETREL ORCA SEALION ANCHOVY TIDEPOOL KELP GULL PORPOISE ALBATROSS SHORELINE KRILL SHOAL STRAIT BLUFF SEABIRD PLANKTON")),

            new("South Korea", "Hàn Quốc", "Jeju Sunrise", "Bình minh Jeju", "south-korea",
                ("Jeju island", "Đảo Jeju", "BASALT CRATER TUFF VOLCANIC HALLASAN MANDARIN CANOLA SEASHELL CLOVE PENINSULA CINDER GROTTO LAVATUBE CAIRN ABALONE SEAWEED HEADLAND SHORELINE"),
                ("Temple gardens", "Vườn chùa", "PAGODA LOTUS COURTYARD BAMBOO FOOTBRIDGE GRANITE BELLTOWER PAVILION LANTERN ROOFING GINKGO CYPRESS CAMELLIA STAIRWAY DRAGON GATEHOUSE INCENSE FOUNTAIN"),
                ("Korean cooking", "Ẩm thực Hàn Quốc", "KIMCHI BIBIMBAP BULGOGI MANDU GOCHUJANG DOENJANG SESAME PERILLA NORI RICECAKE SCALLION TOFU NOODLES DUMPLING SOYBEAN RADISH ANCHOVY STRAINER")),

            new("Slovenia", "Slovenia", "Bled Bell", "Chuông hồ Bled", "slovenia",
                ("Lake Bled", "Hồ Bled", "ISLAND BELLTOWER CASTLE ROWBOAT JETTY FRESCO PIER LAKESHORE REFLECTION WILLOW SPRUCE ALPINE PATHWAY CREAMCAKE CHURCH STAIRWAY LIMESTONE CORMORANT"),
                ("Julian Alps", "Dãy Julian Alps", "TRIGLAV KARAVANKE DOLOMITE AVALANCHE EDELWEISS GENTIAN MARMOT CHAMOIS WATERFALL KARST MEADOW PINNACLE SUMMIT GRAVEL BIVOUAC VALLEY CREVASSE SNOWLINE"),
                ("Caves and rivers", "Hang động và sông", "POSTOJNA SKOCJAN KARST CAVERN GROTTO CALCITE STALACTITE STALAGMITE SINKHOLE LIMESTONE GOUR POOL RIVERBED CAVING CHAMBER DRIPSTONE AQUIFER SPELEOTHEM"))
        };

        internal static (string theme, string vietnamese, string[] words)[] ExtendLevels(
            (string theme, string vietnamese, string[] words)[] original)
        {
            var levels = new List<(string theme, string vietnamese, string[] words)>(original);
            var usedWordSets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var level in original)
            {
                var words = (string[])level.words.Clone();
                Array.Sort(words, StringComparer.Ordinal);
                usedWordSets.Add(string.Join(" ", words));
            }
            foreach (var route in Routes)
            {
                var banks = Array.ConvertAll(route.Themes, theme =>
                {
                    var candidates = theme.bank.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    foreach (string word in candidates)
                        if (word.Length < 3 || word.Length > 12)
                            throw new InvalidOperationException($"Unsupported target length in {theme.theme}: {word}.");
                    return candidates;
                });
                var random = new Random(81721 + levels.Count * 1777);
                for (int variant = 0; variant < LevelsPerTheme; variant++)
                for (int i = 0; i < banks.Length; i++)
                {
                    var (theme, vietnamese, _) = route.Themes[i];
                    string[] words = PickWords(banks[i], usedWordSets, random);
                    levels.Add((theme, vietnamese, words));
                }
            }
            return levels.ToArray();
        }

        private static string[] PickWords(string[] candidates, HashSet<string> usedWordSets, Random random)
        {
            var pool = (string[])candidates.Clone();
            for (int attempt = 0; attempt < 250; attempt++)
            {
                for (int i = 0; i < TargetsPerLevel; i++)
                {
                    int next = random.Next(i, pool.Length);
                    (pool[i], pool[next]) = (pool[next], pool[i]);
                }

                var words = new string[TargetsPerLevel];
                Array.Copy(pool, words, words.Length);
                if (HasNestedTarget(words)) continue;
                Array.Sort(words, StringComparer.Ordinal);
                if (usedWordSets.Add(string.Join(" ", words))) return words;
            }
            throw new InvalidOperationException("Too few word combinations for a destination theme.");
        }

        private static bool HasNestedTarget(string[] words)
        {
            for (int i = 0; i < words.Length; i++)
            {
                char[] reversed = words[i].ToCharArray();
                Array.Reverse(reversed);
                string backwards = new string(reversed);
                for (int j = 0; j < words.Length; j++)
                    if (i != j && (words[j].Contains(words[i], StringComparison.Ordinal) ||
                        words[j].Contains(backwards, StringComparison.Ordinal))) return true;
            }
            return false;
        }

        internal static (string name, string vietnamese, string stamp, string stampVi, int first, int count, string artwork)[] ExtendRegions(
            (string name, string vietnamese, string stamp, string stampVi, int first, int count, string artwork)[] original)
        {
            var regions = new List<(string name, string vietnamese, string stamp, string stampVi, int first, int count, string artwork)>(original);
            int first = FirstLevelIndex;
            foreach (var route in Routes)
            {
                int count = route.Themes.Length * LevelsPerTheme;
                regions.Add((route.Name, route.Vietnamese, route.Stamp, route.StampVi, first, count, route.Artwork));
                first += count;
            }
            return regions.ToArray();
        }
    }
}
