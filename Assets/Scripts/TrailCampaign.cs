using System;

namespace WordPuzzle
{
    internal static class TrailCampaign
    {
        internal const int OriginalLevelCount = 12;

        private static readonly (string theme, string vietnamese, string[] words)[] FirstHundred =
        {
            // New Zealand, Japan, Norway (1–12)
            Level("Garden birds", "Chim trong vườn", "ROBIN FINCH WREN DOVE SWIFT"),
            Level("Forest trail", "Đường rừng", "MOSS FERN CEDAR PINE ACORN BIRCH"),
            Level("Fresh fruit", "Trái cây tươi", "PEACH MANGO PAPAYA PLUM CHERRY GUAVA"),
            Level("Ocean life", "Sự sống đại dương", "CORAL WHALE SHARK SQUID OTTER MANTA"),
            Level("A cup of tea", "Một tách trà", "KETTLE MUG HONEY MINT GINGER LEMON STEEP"),
            Level("Night sky", "Trời đêm", "COMET ECLIPSE ORBIT METEOR LUNAR NEBULA SATURN"),
            Level("Art studio", "Xưởng vẽ", "PALETTE CANVAS PASTEL INK SKETCH BRUSH EASEL"),
            Level("Wild flowers", "Hoa dại", "POPPY DAISY VIOLET LUPINE MALLOW CLOVER ASTER"),
            Level("On the farm", "Nông trại", "TRACTOR ORCHARD BARLEY PASTURE CHICKEN BARN GOAT WHEAT"),
            Level("Hiking gear", "Đồ đi bộ", "COMPASS RUCKSACK LANTERN CANTEEN JACKET BOOTS MAP WHISTLE"),
            Level("City streets", "Phố thị", "LIBRARY TROLLEY MARKET PAVEMENT STATION FOUNTAIN BRIDGE TUNNEL"),
            Level("Island shore", "Bờ đảo", "LAGOON SEASHELL DRIFTWOOD PEBBLE COVE TIDELINE SAND SEAGULL"),

            // Canada (13–20)
            Level("Boreal woods", "Rừng phương Bắc", "SPRUCE TAMARACK LARCH NEEDLES SAPLING CONIFER GROVE THICKET"),
            Level("Maple season", "Mùa lá phong", "MAPLE SYRUP BUCKET SUGAR LADLE BOILER PANCAKE SPIGOT"),
            Level("Lake wildlife", "Động vật ven hồ", "BEAVER LOON MUSKRAT KINGFISHER HERON TURTLE MINNOW CRAYFISH"),
            Level("Camp kitchen", "Bếp dã ngoại", "SKILLET BURNER SPATULA KETTLE COOLER MATCHES APRON TONGS"),
            Level("Canoe trip", "Chuyến chèo xuồng", "CANOE PORTAGE PADDLE THWART EDDY RAPIDS YOKE OARLOCK"),
            Level("Rocky slopes", "Sườn núi đá", "SUMMIT RIDGE TALUS MORAINE SCREE GLACIER CIRQUE PASS"),
            Level("Winter layers", "Trang phục mùa đông", "PARKA MITTENS THERMAL BEANIE GAITER SCARF FLEECE SNOWSHOE"),
            Level("Cabin evening", "Buổi tối trong nhà gỗ", "HEARTH EMBERS CHIMNEY KINDLING QUILT CANDLE MANTEL LOGS"),

            // Portugal (21–28)
            Level("Old harbor", "Bến cảng xưa", "WHARF ANCHOR PIER BUOY SLOOP RUDDER TILLER BOLLARD"),
            Level("Ceramic tiles", "Gạch men", "GROUT MOSAIC GLAZE KILN PANEL PIGMENT CLAY PATTERN"),
            Level("Bakery tray", "Khay bánh", "CUSTARD PASTRY TART DOUGH BUTTER SIEVE WHISK OVEN"),
            Level("Olive grove", "Vườn ô liu", "OLIVE PRESS BRINE HARVEST BRANCH ROOTS TERRACE BASKET"),
            Level("Fishing boats", "Thuyền đánh cá", "TRAWLER NETTING FLOAT SARDINE MACKEREL CODFISH CREEL CAPSTAN WINCH"),
            Level("Town square", "Quảng trường", "PORTICO COBBLES BALCONY BELLTOWER ARCADE LAMPPOST CLOCK STATUE KIOSK"),
            Level("Vineyard", "Vườn nho", "GRAPEVINE TRELLIS CLUSTER CELLAR VINTAGE BARREL BOTTLE CORK VINTER"),
            Level("Coastal cliffs", "Vách đá ven biển", "HEADLAND OUTCROP SEAARCH CAVERN LEDGE CREVICE FOAM BREAKER BLUFF"),

            // Costa Rica (29–36)
            Level("Rainforest birds", "Chim rừng mưa", "TOUCAN MACAW TANAGER MANAKIN QUETZAL TROGON MOTMOT PARAKEET OROPENDOLA"),
            Level("Forest canopy", "Tán rừng", "CANOPY LIANA EPIPHYTE ORCHID BRANCH BROMELIAD FOLIAGE STRATUM CECROPIA"),
            Level("Cloud forest", "Rừng mây", "MIST DEWDROP HUMIDITY LICHEN LIVERWORT TREEFERN FUNGUS WATERFALL GULLY"),
            Level("Frog pond", "Ao ếch", "TADPOLE TREEFROG TOAD CROAK ALGAE DUCKWEED MARSH LILYPAD PONDWEED"),
            Level("Butterfly house", "Nhà bướm", "MORPHO MONARCH COCOON PUPA NECTAR ANTENNA WING PATTERN MIGRATION"),
            Level("Turtle nesting", "Bãi rùa làm tổ", "HATCHLING HAWKSBILL LOGGERHEAD FLIPPER TRACKS NESTING EGGS BEACH DUNE"),
            Level("Coffee harvest", "Thu hoạch cà phê", "ARABICA BEANS ROAST GRINDER FILTER BREW CHERRY PULPER DRYING"),
            Level("Rainforest mammals", "Thú rừng mưa", "SLOTH JAGUAR TAPIR COATI OCELOT CAPUCHIN PECCARY AGOUTI TAYRA"),

            // Morocco (37–44)
            Level("Desert caravan", "Đoàn lữ hành sa mạc", "CAMEL CARAVAN SADDLE OASIS WATERSKIN HORIZON DUNES TRADER SANDBANK"),
            Level("Spice stalls", "Quầy gia vị", "CUMIN PAPRIKA SAFFRON TURMERIC CINNAMON CARAWAY SUMAC CORIANDER ANISE"),
            Level("Weaving room", "Xưởng dệt", "LOOM SHUTTLE WEFT WARP SELVEDGE SPOOL BRAID FRINGE TASSEL"),
            Level("Courtyard garden", "Vườn sân trong", "RIAD COURTYARD TRELLIS JASMINE FOUNTAIN CISTERN CYPRESS CITRUS PLANTER"),
            Level("Clothes market", "Chợ quần áo", "TUNIC KAFTAN SASH ROBE SLIPPER LEATHER COTTON THREAD EMBROIDERY"),
            Level("Pottery wheel", "Bàn xoay gốm", "STONEWARE PORCELAIN TERRACOTTA FETTLE BISQUE ENGOBE TURNING VESSEL WHEEL"),
            Level("Atlas passes", "Đèo dãy Atlas", "GULLY GORGE HAIRPIN PLATEAU TRAVERSE CAIRN ORCHARD RAVINE TERRACE"),
            Level("Night market", "Chợ đêm", "LANTERN STALL VENDOR GRIDDLE KEBAB BREAD OLIVE SAMOVAR MINT"),

            // Iceland (45–52)
            Level("Geothermal fields", "Cánh đồng địa nhiệt", "GEYSER FUMAROLE HOTSPRING MUDPOOL STEAM MINERAL SILICA SULFUR BASIN VENT"),
            Level("Lava flows", "Dòng dung nham", "PAHOEHOE CINDER BASALT PUMICE SCORIA OBSIDIAN TEPHRA LAVATUBE CALDERA RIFT"),
            Level("Ice cave", "Hang băng", "ICICLE CREVASSE SERAC FROST SNOWPACK ICEFALL TUNNEL MELTWATER CRYSTAL FROZEN"),
            Level("Atlantic seabirds", "Chim biển Đại Tây Dương", "PUFFIN GUILLEMOT RAZORBILL GANNET FULMAR KITTIWAKE PETREL SKUA TERN SHEARWATER"),
            Level("Waterfalls", "Thác nước", "CASCADE TORRENT CATARACT PLUNGE SPRAY GORGE CHUTE RAPIDS POOL WATERCOURSE"),
            Level("Coast and tide", "Bờ biển và thủy triều", "TIDAL ESTUARY FLOOD SWELL SURF CURRENT UNDERTOW SALTWATER SHOAL BREAKWATER"),
            Level("Weather station", "Trạm khí tượng", "BAROMETER ANEMOMETER RAIN GAUGE WINDSOCK STATION WINDCHILL ISOBAR FORECAST SQUALL"),
            Level("Aurora watch", "Ngắm cực quang", "AURORA CURTAIN GLOW MAGNETIC SOLAR PARTICLE EMISSION FLICKER ZENITH TWILIGHT"),

            // Vietnam (53–60)
            Level("Delta orchards", "Vườn cây đồng bằng", "MANGOSTEEN RAMBUTAN SOURSOP LONGAN JACKFRUIT SAPODILLA POMELO DURIAN COCONUT BANANA"),
            Level("Floating market", "Chợ nổi", "BARGE SAMPAN OARSMAN PRODUCE HAWKER MOORING BUNDLE MELON WATERWAY CANOPY"),
            Level("Rice terraces", "Ruộng bậc thang", "SEEDLING IRRIGATION PADDY TERRACE PLOUGH THRESHER HUSK WINNOW STUBBLE GRANARY"),
            Level("A noodle kitchen", "Bếp nấu mì", "NOODLES BROTH BASIL SCALLION CILANTRO CHILLI SHALLOT STARANISE STRAINER CHOPSTICKS"),
            Level("Limestone bay", "Vịnh đá vôi", "LIMESTONE KARST PINNACLE ISLET GROTTO STALACTITE STALAGMITE INLET CAVITY SEDIMENT"),
            Level("Under the palms", "Dưới tán cọ", "PALM FROND PETIOLE FIBER RATTAN BAMBOO CANE REED LEAFLET MULCH"),
            Level("Lacquer workshop", "Xưởng sơn mài", "RESIN LACQUER POLISH INLAY EGGSHELL PIGMENT SANDPAPER BURNISH SEALANT VARNISH"),
            Level("Festival lanterns", "Lễ hội đèn lồng", "LANTERN SILK PAPER FRAME TASSEL CANDLE WICK GLOW REFLECTION PARADE"),

            // Greece (61–68)
            Level("Ancient columns", "Cột đá cổ", "DORIC IONIC CAPITAL SHAFT PLINTH FLUTING PEDIMENT ENTABLATURE MARBLE ACANTHUS"),
            Level("Aegean sailing", "Chèo thuyền biển Aegea", "CATAMARAN MAINSAIL HALYARD SHEET CLEAT BERTH WINDWARD LEEWARD BOSUN MOORING"),
            Level("Island cookery", "Ẩm thực đảo", "OREGANO THYME ROSEMARY TARRAGON FETA YOGURT CAPERS ZUCCHINI AUBERGINE FENNEL"),
            Level("Olive harvest", "Thu hoạch ô liu", "CULTIVAR BRANCH RAKING CRUSHER EXTRACT BRINING RIPENESS CANOPY PRESS ORCHARD"),
            Level("Archaeology dig", "Khai quật khảo cổ", "EXCAVATION TRENCH TROWEL ARTIFACT SHERD STRATUM CONTEXT DATUM SEDIMENT SIFTING SURVEY"),
            Level("Marble studio", "Xưởng điêu khắc đá", "CHISEL MALLET RASP ABRASIVE BASRELIEF SCULPTURE SCULPTOR STATUE PEDESTAL WORKBENCH PATINA"),
            Level("Ancient theater", "Nhà hát cổ", "THEATER ORCHESTRA TRAGEDY COMEDY CHORUS MASK COSTUME DIALOGUE AUDIENCE STAGE ECHO"),
            Level("Mountain herbs", "Thảo mộc đồi núi", "SAVORY MARJORAM BAYLEAF LAVENDER SAGE MUGWORT NETTLE CHAMOMILE MINT BALM HYSSOP"),

            // Kenya (69–76)
            Level("Savanna wildlife", "Động vật xavan", "CHEETAH LEOPARD GIRAFFE ZEBRA IMPALA GAZELLE WARTHOG HYENA WILDEBEEST ELEPHANT JACKAL"),
            Level("Watering hole", "Vũng nước mùa khô", "HIPPO CROCODILE WALLOW POOL MUDDY SEEP TRACKS BANKS REEDS FOOTPRINT SPRING"),
            Level("Grassland birds", "Chim đồng cỏ", "OSTRICH BUSTARD HORNBILL STARLING LAPWING FRANCOLIN WEAVER ROLLER KITE EAGLE GUINEAFOWL"),
            Level("Field survey", "Khảo sát thực địa", "TRANSECT QUADRAT COMPASS BINOCULARS WAYPOINT JOURNAL CENSUS SAMPLE CANOPY TRACKING HABITAT"),
            Level("Acacia woodland", "Rừng keo", "ACACIA BAOBAB THORNS PODS COPPICE CROWN HEARTWOOD SAPWOOD NODULE SEEDPOD UNDERSTORY"),
            Level("Rift Valley", "Thung lũng tách giãn", "ESCARPMENT BASIN FAULT UPLIFT BEDROCK GRABEN HORST TERRACE RIDGELINE LAVA VOLCANO"),
            Level("Petal and nectar", "Cánh hoa và mật", "NECTARY POLLINATOR STAMEN PISTIL POLLEN ANTHER FILAMENT COROLLA SEPALS PETALS HONEYBEE"),
            Level("Nature reserve", "Khu bảo tồn", "RANGER RESERVE SANCTUARY WILDLIFE CORRIDOR REFUGE HABITAT RECOVERY MONITORING RESTORATION TRACKERS"),

            // Australia (77–84)
            Level("Coral reef", "Rạn san hô", "BRANCHING ANEMONE CLOWNFISH WRASSE PARROTFISH DAMSELFISH MORAY GROUPER CORALLINE POLYP LAGOON"),
            Level("Eucalyptus woods", "Rừng bạch đàn", "EUCALYPTUS GUMNUT KOALA KOOKABURRA LORIKEET COCKATOO POSSUM WALLABY WALLAROO WOMBAT BILBY"),
            Level("Tidal pools", "Vũng nước thủy triều", "BARNACLE LIMPET ABALONE MUSSEL PERIWINKLE URCHIN STARFISH CHITON ISOPOD ANEMONE GOBY"),
            Level("Outback tracks", "Đường mòn nội địa", "BILLABONG SPINIFEX MALLEE DUSTY TRACK WINDMILL SALTBUSH REDSAND CATTLE HOMESTEAD ROADCUT"),
            Level("Songbirds", "Chim hót", "LYREBIRD MAGPIE BOWERBIRD HONEYEATER WHISTLER FAIRYWREN TREECREEPER BUTCHERBIRD FANTAIL PARDALOTE MINER"),
            Level("Diving gear", "Dụng cụ lặn", "WETSUIT FLIPPERS SNORKEL MASK REGULATOR CYLINDER BUOYANCY PRESSURE GAUGE DEPTHLINE WEIGHTS"),
            Level("Sandstone country", "Xứ đá sa thạch", "SANDSTONE MONOLITH ESCARPMENT SILTSTONE SEDIMENT LAMINATION CEMENTATION WEATHERING FRACTURE GORGE PETROGLYPH"),
            Level("Sunlit coast", "Bờ biển đầy nắng", "BREAKERS LIFEGUARD SANDBAR BEACHGRASS BOARDWALK RIPTIDE TIDEMARK SUNDIAL SEACLIFF LOOKOUT PROMONTORY"),

            // Chile (85–92)
            Level("Desert observatory", "Đài quan sát sa mạc", "TELESCOPE APERTURE EYEPIECE FINDERSCOPE COLLIMATION DETECTOR EXPOSURE TRACKING DOME SPECTRUM ZENITH STARFIELD"),
            Level("Atacama minerals", "Khoáng vật Atacama", "HALITE GYPSUM BORAX NITRATE ANHYDRITE CALCITE QUARTZ MALACHITE ARAGONITE HEMATITE LIMONITE FELDSPAR"),
            Level("Patagonian ice", "Băng hà Patagonia", "GLACIER CREVASSE ICEFIELD MORAINE TERMINUS CALVING ICEBERG MELTWATER OUTWASH DRUMLIN TILL FJORD"),
            Level("Southern forest", "Rừng phương Nam", "BEECH NOTHOFAGUS CANOPY MYCELIUM MUSHROOM MESIC LICHEN HUMUS UNDERSTORY DEADWOOD SEEDLING EPIPHYTE"),
            Level("Volcanic ash", "Tro núi lửa", "ASHFALL AIRFALL PUMICE IGNIMBRITE TEPHRA LAPILLI PYROCLASTIC VOLCANISM ERUPTION MAGMA VENT CRATER"),
            Level("Pacific shore", "Bờ Thái Bình Dương", "PELAGIC GULL CORMORANT PELICAN OTARIID SEALION ANCHOVETA SANDPIPER KELP SUBTIDAL UPWELLING ESTUARY"),
            Level("Mountain weather", "Thời tiết vùng núi", "ALTIPLANO OROGRAPHIC LAPSE ADIABATIC CLOUDBANK ANVIL SNOWLINE FROSTLINE WHITEOUT WINDSHEAR RIME THERMAL"),
            Level("Stargazer's notes", "Sổ tay ngắm sao", "ASTERISM PARALLAX ECLIPTIC MERIDIAN AZIMUTH DECLINATION EQUINOX SOLSTICE OCCULTATION TRANSIT REFRACTION ALBEDO"),

            // Peru (93–100)
            Level("Andean textiles", "Dệt vải Andes", "ALPACA VICUNA LLAMA SPINDLE WARP WEFT BROCADE TAPESTRY COCHINEAL NATURALDYE HERRINGBONE OVERCAST"),
            Level("Terraced highlands", "Ruộng bậc thang vùng cao", "SOUTHFACING FOOTPATH AGRICULTURE TERRACING IRRIGATION DRAINAGE FOUNDATION STONEWORK MASONRY CANTILEVER CHANNEL RETAINING"),
            Level("Highland harvest", "Mùa gặt vùng cao", "QUINOA AMARANTH KANIWA SORGHUM BARLEY POTATO MAIZE TUBER SEEDSTOCK HARVEST THRESHING MALTING"),
            Level("Mountain crossing", "Vượt đèo vùng cao", "RIDGELINE TRAVERSE ALTITUDE ACCLIMATE SWITCHBACK WAYMARK OVERHANG BIVOUAC SCREE CRAMPONS CARABINER HEADLAMP"),
            Level("Forest rivers", "Sông giữa rừng", "CATARACT WATERSHED HEADWATERS MEANDER OXBOW DEPOSITION FLOODPLAIN TRIBUTARY SANDSPIT ALLUVIUM BACKWATER STREAMBED"),
            Level("Amazon research", "Nghiên cứu Amazon", "BIODIVERSITY SPECIMEN HERBARIUM FIELDNOTES STRATIFIED MICROHABITAT ECOREGION DECOMPOSER POLLINATION DISPERSAL TAXONOMY GENUS"),
            Level("Heritage masonry", "Kỹ thuật xây đá cổ", "ASHLAR MEGALITH POLYGONAL DOVETAIL LINTEL KEYSTONE BUTTRESS STONECUTTER MORTISE TENON STONEMASON DRYSTONE"),
            Level("The explorer's journal", "Nhật ký nhà thám hiểm", "CARTOGRAPHY TOPOGRAPHIC BREADCRUMBS COORDINATES WAYFINDING WAYPOINTS TRAVELLOG OBSERVATION INVENTORY MILESTONE ITINERARY DISCOVERY")
        };

        private static readonly (string name, string vietnamese, string stamp, string stampVi, int first, int count, string artwork)[] OriginalRegions =
        {
            ("New Zealand", "New Zealand", "Fern Coast", "Bờ biển dương xỉ", 0, 4, "new-zealand"),
            ("Japan", "Nhật Bản", "Lantern Lane", "Phố đèn lồng", 4, 4, "japan"),
            ("Norway", "Na Uy", "Fjord Crossing", "Vịnh phương Bắc", 8, 4, "norway"),
            ("Canada", "Canada", "Boreal Lake", "Hồ phương Bắc", 12, 8, "canada"),
            ("Portugal", "Bồ Đào Nha", "Harbor Tiles", "Gạch men bến cảng", 20, 8, "portugal"),
            ("Costa Rica", "Costa Rica", "Cloud Canopy", "Tán rừng mây", 28, 8, "costa-rica"),
            ("Morocco", "Ma Rốc", "Desert Caravan", "Đoàn lữ hành", 36, 8, "morocco"),
            ("Iceland", "Iceland", "Blue Ice", "Băng xanh", 44, 8, "iceland"),
            ("Vietnam", "Việt Nam", "Delta Lantern", "Đèn lồng miền sông nước", 52, 8, "vietnam"),
            ("Greece", "Hy Lạp", "Aegean Marble", "Đá cẩm thạch Aegea", 60, 8, "greece"),
            ("Kenya", "Kenya", "Acacia Dawn", "Bình minh rừng keo", 68, 8, "kenya"),
            ("Australia", "Úc", "Reef Passage", "Lối qua rạn san hô", 76, 8, "australia"),
            ("Chile", "Chile", "Atacama Sky", "Bầu trời Atacama", 84, 8, "chile"),
            ("Peru", "Peru", "Andean Trail", "Đường mòn Andes", 92, 8, "peru")
        };

        internal static readonly (string theme, string vietnamese, string[] words)[] Levels =
            TrailExpansion.ExtendLevels(FirstHundred);

        internal static readonly (string name, string vietnamese, string stamp, string stampVi, int first, int count, string artwork)[] Regions =
            TrailExpansion.ExtendRegions(OriginalRegions);

        internal static int BoardSize(int level) => level switch
        {
            < 2 => 7,
            < 5 => 8,
            < 9 => 9,
            < 44 => 10,
            < 84 => 11,
            _ => 12
        };

        internal static int RegionIndex(int level)
        {
            for (int index = Regions.Length - 1; index > 0; index--)
                if (level >= Regions[index].first) return index;
            return 0;
        }

        internal static int EndOfRegion(int index) => Regions[index].first + Regions[index].count;

        private static (string theme, string vietnamese, string[] words) Level(string theme, string vietnamese, string words) =>
            (theme, vietnamese, words.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
