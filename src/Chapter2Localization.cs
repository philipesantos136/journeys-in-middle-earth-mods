using FFG.Common;

namespace JimeMods
{
    /// <summary>
    /// Textos PT-BR do Capitulo 2 (9902 - Assado de Carneiro) seguindo o padrao oficial de
    /// docs/reference/localization-and-narrative.md: glifos Unicode nativos, narrativa curta
    /// em [i]...[/i], zero regras amarelas e sem explicacao de regras basicas do manual.
    /// </summary>
    internal static class Chapter2Localization
    {
        private const string GlyphWisdom = "\uF460";
        private const string GlyphSpirit = "\uF461";
        private const string GlyphAgility = "\uF462";
        private const string GlyphMight = "\uF463";
        private const string GlyphFear = "\uF468";
        private const string GlyphDamage = "\uF469";
        private const string GlyphSuccess = "\uF46B";
        private const string GlyphWit = "\uF472";
        private const string GlyphAction = "\uF475";

        public static void RegisterAll()
        {
            // Metadados da aventura 9902 (exibidos no MapRoom, RestScene e HUD)
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_2_NAME", "Assado de Carneiro");
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_2_LOC", "Capa dos Trolls");
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_2_REST",
                "[i]Atrás do Condado, a Estrada do Leste mergulha em nuvens cinzentas e chuva incessante. A Companhia deixa as colinas macias para trás e adentra as Terras Solitárias — onde fogueiras distantes podem ser salvação ou armadilha.[/i]");

            // Nomes dos 3 Trolls nomeados (Ato 2)
            Localization.ReplaceKey("CH2_ENEMY_TOM", "Tom");
            Localization.ReplaceKey("CH2_ENEMY_BERT", "Bert");
            Localization.ReplaceKey("CH2_ENEMY_WILLIAM", "William");

            // Objetivos brancos no HUD (sem regras amarelas)
            Localization.ReplaceKey("CH2_OBJ_ACT1_SEARCH",
                "Explore a floresta chuvosa e encontre a origem da luz vermelha.");
            Localization.ReplaceKey("CH2_OBJ_ACT2_TROLLS",
                "Enfrente os trolls ou segure-os até o amanhecer ({0}/{1}).");
            Localization.ReplaceKey("CH2_OBJ_ACT3_KEY",
                "Recupere a chave na clareira dos trolls.");
            Localization.ReplaceKey("CH2_OBJ_ACT3_CAVE",
                "Abra a toca dos trolls e recupere o tesouro.");

            // Introducao, heranca do Cap 1 e posicionamento inicial
            Localization.ReplaceKey("CH2_INTRO_NARRATIVE",
                "[i]Dias de chuva gelada transformaram a Estrada do Leste em um mar de lama. As colinas verdes do Condado ficaram para trás e agora somente matagais escuros, pontes gastas e ruínas silenciosas cercam a Companhia.\n\nAo cair da noite, os pôneis relincham agitados sob o vento cortante — e, em algum ponto distante entre as copas, um clarão avermelhado pulsa por trás da névoa.[/i]");
            Localization.ReplaceKey("CH2_PLACE_HEROES_START",
                "[i]A tempestade castiga a estrada enquanto a Companhia se reagrupa na entrada da floresta. Trilhas distintas mergulham na névoa — e em algum lugar à frente arde a luz vermelha.[/i]\n\nColoque os heróis conforme indicado. Cada herói [b]examina 2[/b].\n\n[b]Objetivo atualizado:[/b] Explore a floresta chuvosa e encontre a origem da luz vermelha.");
            Localization.ReplaceKey("CH2_CARRYOVER_BONUS",
                "[i]Com o contrato assinado em Bolsão e as mochilas organizadas antes do amanhecer, a Companhia encara o temporal com moral elevado e provisões secas.[/i]\n\nCada herói ganha 1 inspiração.");
            Localization.ReplaceKey("CH2_CARRYOVER_PENALTY",
                "[i]A partida apressada de Bolsão deixou capas encharcadas, mantimentos mal amarrados e os ânimos à flor da pele sob a chuva fria.[/i]\n\nAumente a ameaça em 2. Um herói testa " + GlyphSpirit + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_CARRYOVER_PENALTY_PASS",
                "[i]Com voz firme, você reorganiza a marcha sob a chuva antes que o desânimo domine o grupo.[/i]\n\nCada herói ganha 1 inspiração.");
            Localization.ReplaceKey("CH2_CARRYOVER_PENALTY_FAIL",
                "[i]O cansaço da fuga enfim cobra seu preço no meio do lamaçal.[/i]\n\nEscolha um herói para sofrer 1 " + GlyphFear + " e 1 " + GlyphDamage + " virados para baixo.");
            Localization.ReplaceKey("CH2_CARRYOVER_CHOOSE_HERO",
                "Selecione o herói que sofre 1 " + GlyphFear + " e 1 " + GlyphDamage + " virados para baixo.");
            Localization.ReplaceKey("CH2_CARRYOVER_WAGON_BONUS",
                "[i]O baú resgatado da carroça de Gandalf rende ervas aromáticas e capas enceradas que protegem a Companhia da tempestade.[/i]\n\nReduza a ameaça em 1. Cada herói [b]examina 1[/b] adicional na preparação.");
            Localization.ReplaceKey("CH2_CARRYOVER_WAGON_BONUS_ZERO",
                "[i]O baú resgatado da carroça de Gandalf rende ervas aromáticas e capas enceradas que protegem a Companhia da tempestade.[/i]\n\nCada herói ganha 1 inspiração e [b]examina 1[/b] adicional na preparação.");
            Localization.ReplaceKey("CH2_OPENING_STORM_TEST",
                "[i]Um relâmpago rasga as nuvens baixas sobre a Estrada do Leste! Assustados pelo trovão, os pôneis da carga disparam na lama enquanto os fardos ameaçam cair ribanceira abaixo. {0} salta à frente para segurar as rédeas.[/i]\n\n{0} testa " + GlyphAgility + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH2_OPENING_STORM_PASS",
                "[i]{0} domina os animais a tempo e aproveita o clarão do relâmpago para enxergar fumaça erguendo-se além das árvores.[/i]\n\n{0} ganha 2 inspirações. Os demais heróis ganham 1 inspiração.");
            Localization.ReplaceKey("CH2_OPENING_STORM_FAIL",
                "[i]Os cascos levantam lama fria e o alvoroço ecoa pela floresta adormecida antes que os pôneis se acalmem.[/i]\n\n{0} sofre 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");
            Localization.ReplaceKey("CH2_PLACE_DARKNESS",
                "[i]Uma sombra fria se espalha sobre este trecho da mata.[/i]\n\nColoque uma ficha de escuridão conforme indicado.");
            Localization.ReplaceKey("CH2_ACT2_BANNER",
                "[i]As pistas convergem numa fumaça densa e cheiro de assado entre as árvores. Chegou a hora de seguir até a clareira dos trolls.[/i]");
            Localization.ReplaceKey("CH2_HINT_LANDMARK_FMT",
                "[i]Pelo terreno e pela fumaça ao longe, o rastro principal segue além {0}.[/i]");
            Localization.ReplaceKey("CH2_HINT_NEAR_OBJECTIVE",
                "[i]O cheiro forte de fumaça e carneiro assado indica que a clareira dos trolls está logo adiante![/i]");

            // Descrições ambientais das 16 peças (alinhadas à arte oficial)
            Localization.ReplaceKey("CH2_TILE_DESC_START",
                "[i]A estrada de terra encharcada corta a mata fechada sob o vento gelado do leste.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_BRIDGE",
                "[i]A ponte de madeira encharcada range sobre a correnteza escura do rio.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_MUD",
                "[i]O solo afunda num lamaçal escuro junto ao córrego, engolindo as botas e ameaçando derrubar as cargas dos pôneis.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_CAMP",
                "[i]Sob galhos retorcidos, uma clareira abriga pedras antigas e um lugar improvisado para acampar.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_WATCH_HILL",
                "[i]Do alto da colina em ruínas, o olhar alcança quilômetros de copa sombria sob a névoa.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_RUINS",
                "[i]Muros quebrados de uma velha fortificação disputam espaço com o mato molhado.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_BRAMBLE",
                "[i]Galhos caídos, espinheiros e vinhas retorcidas fecham a trilha num túnel sombrio.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_GLOOM",
                "[i]Uma sombra anormal paira entre o rio e as árvores tortas, abafando o som da chuva.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_CABIN",
                "[i]Uma cabana isolada se esconde entre os troncos altos, com a porta entreaberta.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_CLEARING",
                "[i]Árvores tortas e arbustos secos se abrem diante da entrada escura de uma caverna, onde arde a fogueira enorme dos trolls junto a sacos amarrados.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_CAVE",
                "[i]No fundo rochoso da caverna, entre ossos e uma panela de ferro abandonada, acumulam-se o tesouro roubado e o cheiro forte de fumaça.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_EXTRA_HOLLOW",
                "[i]Raízes grossas se amontoam à beira de uma dolina envolta por névoa tênue.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_EXTRA_WOODS",
                "[i]Troncos largos escondem a trilha principal sob a copa fechada.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_EXTRA_RIDGE",
                "[i]Cumes íngremes e grama escorregadia testam cada passo da escalada.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_EXTRA_GLADE",
                "[i]Uma campina de flores silvestres sobrevive em meio à floresta hostil.[/i]");
            Localization.ReplaceKey("CH2_TILE_DESC_EXTRA_BATTLEFIELD",
                "[i]Lanças quebradas e estandartes podres marcam uma batalha esquecida pelo tempo.[/i]");

            // Botões de ação (com glifo de ação nativo)
            Localization.ReplaceKey("CH2_BTN_EXAMINE_TRACKS", GlyphAction + " Seguir rastros");
            Localization.ReplaceKey("CH2_BTN_CROSS_BRIDGE", GlyphAction + " Atravessar a ponte");
            Localization.ReplaceKey("CH2_BTN_CLEAR_MUD", GlyphAction + " Puxar os pôneis");
            Localization.ReplaceKey("CH2_BTN_SPEAK_GANDALF", GlyphAction + " Ouvir Gandalf");
            Localization.ReplaceKey("CH2_BTN_CALM_DWARVES", GlyphAction + " Acalmar discussão");
            Localization.ReplaceKey("CH2_BTN_SCOUT_LIGHT", GlyphAction + " Observar a luz");
            Localization.ReplaceKey("CH2_BTN_RUINS_SNEAK", GlyphAction + " Contornar sombras");
            Localization.ReplaceKey("CH2_BTN_RUINS_CHARGE", GlyphAction + " Avançar pelas ruínas");
            Localization.ReplaceKey("CH2_BTN_CUT_WEBS", GlyphAction + " Cortar teias");
            Localization.ReplaceKey("CH2_BTN_FREE_PONY", GlyphAction + " Soltar o pônei");
            Localization.ReplaceKey("CH2_BTN_GLOOM_SHADOW", GlyphAction + " Enfrentar a sombra");
            Localization.ReplaceKey("CH2_BTN_GLOOM_BARROW", GlyphAction + " Vasculhar as lápides");
            Localization.ReplaceKey("CH2_BTN_CHECK_SURVIVOR", GlyphAction + " Ajudar viajante");
            Localization.ReplaceKey("CH2_BTN_SEARCH_CABIN", GlyphAction + " Vasculhar cabana");
            Localization.ReplaceKey("CH2_BTN_STEAL_PURSE", GlyphAction + " Furtar a bolsa");
            Localization.ReplaceKey("CH2_BTN_AMBUSH_TROLLS", GlyphAction + " Surpreender trolls");
            Localization.ReplaceKey("CH2_BTN_STALL_DAWN", GlyphAction + " Enrolar até a aurora");
            Localization.ReplaceKey("CH2_BTN_UNTIE_PONIES", GlyphAction + " Soltar os sacos");
            Localization.ReplaceKey("CH2_BTN_TAKE_KEY", GlyphAction + " Pegar a chave");
            Localization.ReplaceKey("CH2_BTN_OPEN_CAVE", GlyphAction + " Abrir a toca");
            Localization.ReplaceKey("CH2_BTN_SEARCH_GOLD", GlyphAction + " Desenterrar o ouro");
            Localization.ReplaceKey("CH2_BTN_CONFRONT", GlyphAction + " Enfrentar");
            Localization.ReplaceKey("CH2_BTN_SACK_CUT", GlyphAction + " Cortar as cordas");
            Localization.ReplaceKey("CH2_BTN_SACK_DISTRACT", GlyphAction + " Imitar voz de troll");

            // Mensagens de posicionamento (PLACE_*)
            Localization.ReplaceKey("CH2_EAST_ROAD_PLACE", "Pegadas frescas cortam a lama à beira da estrada.");
            Localization.ReplaceKey("CH2_BRIDGE_PLACE", "A correnteza arrasta um fardo preso junto à ponte quebrada.");
            Localization.ReplaceKey("CH2_MUD_PLACE", "Um som esganiçado ecoa do lamaçal fundo.");
            Localization.ReplaceKey("CH2_CAMP_GANDALF_PLACE", "Gandalf observa as nuvens ao lado da fogueira apagada.");
            Localization.ReplaceKey("CH2_CAMP_DWARVES_PLACE", "Os anões discutem alto sob a chuva fria.");
            Localization.ReplaceKey("CH2_WATCH_HILL_PLACE", "Um batedor solitário aponta para um clarão vermelho longe dali.");
            Localization.ReplaceKey("CH2_RUINS_PLACE", "Vultos se movem por trás dos muros em ruínas.");
            Localization.ReplaceKey("CH2_SPIDER_PLACE", "Fios pegajosos cobrem os espinheiros à frente.");
            Localization.ReplaceKey("CH2_BRAMBLE_PONY_PLACE", "Um pônei assustado relincha preso aos galhos.");
            Localization.ReplaceKey("CH2_GLOOM_PLACE", "O frio sobrenatural sai das pedras antigas.");
            Localization.ReplaceKey("CH2_CABIN_SURVIVOR_PLACE", "Um rosto pálido espia pela fresta da cabana.");
            Localization.ReplaceKey("CH2_CABIN_SUPPLIES_PLACE", "Caixas reviradas revelam suprimentos esquecidos.");
            Localization.ReplaceKey("CH2_TROLL_CAMPFIRE_PLACE", "Três figuras imensas brigam junto à fogueira dos trolls.");
            Localization.ReplaceKey("CH2_CAPTURED_PONIES_PLACE", "Anões capturados e pôneis se remexem em sacos amarrados perto das sombras da clareira.");
            Localization.ReplaceKey("CH2_TROLL_KEY_PLACE", "Uma chave pesada de ferro caiu perto dos trolls.");
            Localization.ReplaceKey("CH2_CAVE_BLADES_PLACE", "Lâminas antigas brilham no fundo da toca.");
            Localization.ReplaceKey("CH2_CAVE_GOLD_PLACE", "Potes pesados estão empilhados no canto da caverna.");
            Localization.ReplaceKey("CH2_HOLLOW_GOBLINS_PLACE", "Olhos amarelos piscam na borda da dolina.");
            Localization.ReplaceKey("CH2_HOLLOW_TRACKS_PLACE", "Marcas fundas contornam as raízes molhadas.");
            Localization.ReplaceKey("CH2_DEEP_WOODS_CACHE_PLACE", "Um embornal antigo ficou oculto num tronco oco.");
            Localization.ReplaceKey("CH2_DEEP_WOODS_ORCS_PLACE", "Vozes ásperas cruzam a mata fechada.");
            Localization.ReplaceKey("CH2_RIDGE_WARGS_PLACE", "Uivos agudos descem pelos cumes rochosos.");
            Localization.ReplaceKey("CH2_RIDGE_VANTAGE_PLACE", "Uma saliência seca oferece boa visão do vale.");
            Localization.ReplaceKey("CH2_GLADE_FLOWERS_PLACE", "O perfume das flores traz um breve alívio à chuva.");
            Localization.ReplaceKey("CH2_GLADE_AMBUSH_PLACE", "Galhos estalam atrás das flores silvestres.");
            Localization.ReplaceKey("CH2_BATTLEFIELD_RELIC_PLACE", "Um estandarte gasto ainda guarda uma insígnia antiga.");
            Localization.ReplaceKey("CH2_BATTLEFIELD_URUK_PLACE", "Passos marchados ressoam entre as lanças caídas.");

            // Encontros — Inspeção, Teste, Passar, Falhar
            Localization.ReplaceKey("CH2_EAST_ROAD_INSPECT",
                "[i]Rastros largos afundam na estrada rumo ao leste, grandes demais para qualquer homem.[/i]");
            Localization.ReplaceKey("CH2_EAST_ROAD_TEST",
                "[i]Você se abaixa sob a chuva para decifrar o tamanho e a direção das pegadas.[/i]\n\nTeste " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH2_EAST_ROAD_PASS",
                "[i]Pegadas pesadas e marcas de pôneis se espalham por trilhas diferentes sob a chuva. Será preciso dividir esforços para descobrir qual caminho leva à luz vermelha.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_EAST_ROAD_FAIL",
                "[i]A enxurrada apaga parte das marcas e você perde tempo valioso.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH2_BRIDGE_INSPECT",
                "[i]As tábuas escorregadias cedem a cada passo enquanto o rio ruge abaixo.[/i]");
            Localization.ReplaceKey("CH2_BRIDGE_TEST",
                "[i]Você firma a corda nos postes podres para guiar a travessia.[/i]\n\nTeste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_BRIDGE_PASS",
                "[i]Todos cruzam secos e o fardo é salvo da correnteza.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_BRIDGE_FAIL",
                "[i]A madeira estala e o barulho atrai olhos atentos na margem oposta.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH2_MUD_INSPECT",
                "[i]Bolsas de ar e movimento agitam a lama preta no centro da passagem.[/i]");
            Localization.ReplaceKey("CH2_MUD_TEST",
                "[i]Você busca apoio firme nas raízes para puxar o grupo sem afundar.[/i]\n\nTeste " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_MUD_PASS",
                "[i]Você encontra terreno seguro e silencia a travessia pelo pântano.[/i]\n\nReduza a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_MUD_FAIL",
                "[i]Alguém escorrega e criaturas pequenas saltam do fundo da lama.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_CAMP_GANDALF_INSPECT",
                "[i]Gandalf bate o cajado com impaciência: \"Se não sabem acender uma fogueira sem discutir, vou ver se há terreno seco à frente!\"[/i]");
            Localization.ReplaceKey("CH2_CAMP_GANDALF_PASS",
                "[i]Antes de sumir na chuva, o mago deixa um último aceno encorajador à Companhia.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH2_CAMP_DWARVES_INSPECT",
                "[i]Thorin e Balin culpam uns aos outros pela madeira úmida e pela falta de rumo.[/i]");
            Localization.ReplaceKey("CH2_CAMP_DWARVES_TEST",
                "[i]Você intervém para reorganizar a vigília antes que os gritos atraiam predadores.[/i]\n\nTeste " + GlyphSpirit + " ou " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH2_CAMP_DWARVES_PASS",
                "[i]Os anões acalmam-se e apontam um brilho vermelho entre as copas ao longe.[/i]\n\nGanhe 1 inspiração. Você descobriu uma pista. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH2_CAMP_DWARVES_FAIL",
                "[i]A discussão ecoa longe demais e uivos famintos respondem na mata.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH2_WATCH_HILL_INSPECT",
                "[i]A velha torre oferece vista aberta sobre as colinas alagadas.[/i]");
            Localization.ReplaceKey("CH2_WATCH_HILL_TEST",
                "[i]Você limpa a água dos olhos e procura sinais de fumaça contra o céu escuro.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH2_WATCH_HILL_PASS",
                "[i]Entre os troncos tortos brilha uma fogueira grande demais para ser de viajantes comuns.[/i]\n\nAumente o conhecimento em 1. Você descobriu uma pista. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH2_WATCH_HILL_FAIL",
                "[i]O vento gélido traz apenas uivos distantes e nenhuma certeza.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 1.");

            Localization.ReplaceKey("CH2_RUINS_INSPECT",
                "[i]Vultos armados se escondem entre os muros caídos procurando abrigo da tempestade.[/i]");
            Localization.ReplaceKey("CH2_RUINS_TEST_A",
                "[i]Você desliza pelas sombras dos muros tentando descobrir de onde vieram.[/i]\n\nTeste " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH2_RUINS_TEST_B",
                "[i]Você ergue sua arma e enfrenta os invasores antes que cerquem o grupo.[/i]\n\nTeste " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_RUINS_PASS_A",
                "[i]Você escapa sem alerta e identifica o rastro levado para a fogueira.[/i]\n\nReduza a ameaça em 2. Você descobriu uma pista. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_RUINS_FAIL_A",
                "[i]Pedras rolam sob suas botas e os bandidos avançam aos gritos.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_RUINS_PASS_B",
                "[i]O choque inicial desorganiza a emboscada inimiga.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_RUINS_FAIL_B",
                "[i]Mais silhuetas saem das sombras para cercar a clareira.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_SPIDER_INSPECT",
                "[i]Teias espessas cobrem os espinheiros e balançam com algo grande e silencioso acima.[/i]");
            Localization.ReplaceKey("CH2_SPIDER_TEST",
                "[i]Você tenta abrir passagem rápido antes que as presas desçam pela sombra.[/i]\n\nTeste " + GlyphAgility + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH2_SPIDER_PASS",
                "[i]Você corta os fios centrais e recolhe pistas antigas presas no ninho.[/i]\n\nAumente o conhecimento em 1. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_SPIDER_FAIL",
                "[i]Uma aranha enorme salta dos galhos enquanto os fios se prendem ao seu braço.[/i]\n\nSofra 1 " + GlyphDamage + " e 1 " + GlyphFear + " virados para baixo. Aumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_BRAMBLE_PONY_INSPECT",
                "[i]Um dos pôneis fugidos enroscou as rédeas nos espinheiros molhados.[/i]");
            Localization.ReplaceKey("CH2_BRAMBLE_PONY_TEST",
                "[i]Você fala baixo para acalmá-lo e desatar os nós.[/i]\n\nTeste " + GlyphSpirit + "; 1.");
            Localization.ReplaceKey("CH2_BRAMBLE_PONY_PASS",
                "[i]O animal volta à fila trazendo intactos os mantimentos.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_BRAMBLE_PONY_FAIL",
                "[i]O relincho ecoa pela floresta fechada.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH2_GLOOM_INSPECT",
                "[i]Entre as pedras antigas de Arnor, uma presença fria observa a Companhia.[/i]");
            Localization.ReplaceKey("CH2_GLOOM_TEST_A",
                "[i]Você ergue a luz e sustenta o olhar da figura sombria.[/i]\n\nTeste " + GlyphSpirit + " ou " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH2_GLOOM_TEST_B",
                "[i]Você examina as inscrições gravadas nas lápides cobertas de musgo.[/i]\n\nTeste " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH2_GLOOM_PASS_A",
                "[i]A névoa recua por um instante, revelando runas esquecidas.[/i]\n\nAumente o conhecimento em 2. Reduza a ameaça em 1. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_GLOOM_FAIL_A",
                "[i]Um vulto encapuzado emerge do frio entre as árvores.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_GLOOM_PASS_B",
                "[i]Os registros antigos valem o arrepio que sobe pela espinha.[/i]\n\nAumente o conhecimento em 2. Sofra 1 " + GlyphFear + " virado para baixo. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_GLOOM_FAIL_B",
                "[i]Algo antigo desperta sob as pedras rachadas.[/i]\n\nSofra 2 " + GlyphFear + " virados para baixo. Aumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_CABIN_SURVIVOR_INSPECT",
                "[i]Um lenhador assustado sussurra pela porta: \"Três gigantes levaram meus carneiros... e estão logo adiante!\"[/i]");
            Localization.ReplaceKey("CH2_CABIN_SURVIVOR_TEST",
                "[i]Você o acalma para descobrir o atalho até a fogueira.[/i]\n\nTeste " + GlyphSpirit + "; 1.");
            Localization.ReplaceKey("CH2_CABIN_SURVIVOR_PASS",
                "[i]Ele desenha na lama o caminho para a clareira e deseja boa sorte.[/i]\n\nGanhe 1 inspiração. Você descobriu uma pista. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH2_CABIN_SURVIVOR_FAIL",
                "[i]Tomado pelo pavor, ele bate a porta e o deixa sem direção clara.[/i]\n\nAumente a ameaça em 1. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH2_CABIN_SUPPLIES_INSPECT",
                "[i]Os invasores saquearam a despensa da cabana, deixando ferramentas espalhadas.[/i]");
            Localization.ReplaceKey("CH2_CABIN_SUPPLIES_TEST",
                "[i]Você vasculha rápido os caixotes em silêncio.[/i]\n\nTeste " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH2_CABIN_SUPPLIES_PASS",
                "[i]Você recupera tochas secas e provisões valiosas.[/i]\n\nGanhe 2 inspirações. Reduza a ameaça em 1. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_CABIN_SUPPLIES_FAIL",
                "[i]Uma pilha de lenha cai no chão e atrai uma patrulha próxima.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de busca.");

            // Ato 2 — Clareira dos Trolls
            Localization.ReplaceKey("CH2_TROLL_CAMPFIRE_INSPECT",
                "[i]Tom, Bert e William discutem sobre carneiro assado diante da panela imensa. Uma bolsa de couro pende da cintura de William — talvez ainda dê tempo de agir em silêncio.[/i]");
            Localization.ReplaceKey("CH2_TROLL_STEALTH_TEST",
                "[i]Você rasteja entre os arbustos para alcançar a bolsa falante sem despertar os gigantes.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH2_TROLL_STEALTH_PASS",
                "[i]A bolsa grita \"Ei! Quem está aí?\", mas você foge a tempo com os trolls brigando entre si — e enfraquecidos![/i]\n\nPrepare o título [b]Pé-de-Coelho[/b].");
            Localization.ReplaceKey("CH2_TROLL_STEALTH_FAIL",
                "[i]A bolsa berra mais alto que um trovão e William vira sua mão enorme direto para a mata![/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");
            Localization.ReplaceKey("CH2_TROLL_AMBUSH_START",
                "[i]A Companhia irrompe da escuridão antes que os trolls entendam de onde vem o grito![/i]\n\nGanhe 1 inspiração.");
            Localization.ReplaceKey("CH2_TROLL_STALL_INSPECT",
                "[i]Os trolls ainda brigam sobre como cozinhar os prisioneiros enquanto o céu começa a clarear a leste.[/i]");
            Localization.ReplaceKey("CH2_TROLL_STALL_PROMPT",
                "Um ou mais heróis podem testar " + GlyphWit + " ou " + GlyphSpirit + " para enrolar os trolls.\nInforme o total de " + GlyphSuccess + " obtidos.");
            Localization.ReplaceKey("CH2_DAWN_STALL_PASS",
                "[i]\"Sentem em cima! Não, cozinhem na grelha!\" — cada minuto ganho aproxima a aurora.[/i]\n\nReduza a ameaça em 1.");
            Localization.ReplaceKey("CH2_DAWN_STALL_FAIL",
                "[i]Os gigantes percebem o truque e rugem, sacudindo a clareira.[/i]\n\nAumente a ameaça em 2. Sofra 1 " + GlyphFear + " virado para baixo.");
            Localization.ReplaceKey("CH2_DAWN_PETRIFY",
                "[i]A voz de Gandalf imita os trolls pela mata: \"Amanhecer já vai levar vocês!\" — e os primeiros raios de sol rasgam as nuvens. Tom, Bert e William viram pedra sólida no meio do brado![/i]\n\nAumente o conhecimento em 1. Remova os 3 trolls.");
            Localization.ReplaceKey("CH2_TROLLS_DEFEATED_COMBAT",
                "[i]Com um último estrondo, o terceiro troll desaba diante da fogueira. O silêncio volta à clareira e o céu a leste começa a clarear.[/i]\n\nAumente o conhecimento em 1.");

            Localization.ReplaceKey("CH2_CAPTURED_PONIES_INSPECT",
                "[i]Os anões capturados e os pôneis se remexem dentro dos sacos próximos às pedras.[/i]");
            Localization.ReplaceKey("CH2_CAPTURED_PONIES_TEST",
                "[i]Você corta as cordas grossas enquanto evita o alcance das clavas.[/i]\n\nTeste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_CAPTURED_PONIES_PASS",
                "[i]Livre das amarras, a Companhia respira aliviada e retoma a ofensiva.[/i]\n\nReduza a ameaça em 3. Ganhe 1 inspiração. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH2_CAPTURED_PONIES_FAIL",
                "[i]Os nós apertados resistem e um golpe passa raspando.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");

            // Ato 3 — Chave e Toca dos Trolls
            Localization.ReplaceKey("CH2_TROLL_KEY_INSPECT",
                "[i]A chave pesada de ferro caiu no chão lamacento onde William estava.[/i]");
            Localization.ReplaceKey("CH2_TROLL_KEY_PASS",
                "[i]Você ergue a chave da toca dos trolls. Agora o acesso à caverna está aberto.[/i]\n\nDescarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_CAVE_LOCKED",
                "[i]A porta de pedra da toca está trancada por um cadeado enorme.[/i]\n\nRecupere primeiro a chave na clareira dos trolls.");
            Localization.ReplaceKey("CH2_CAVE_BLADES_INSPECT",
                "[i]Entre moedas e caixas velhas repousam lâminas antigas forjadas pelos elfos de Gondolin.[/i]");
            Localization.ReplaceKey("CH2_CAVE_BLADES_PASS",
                "[i]O brilho azul-pálido das espadas afasta o frio da noite. A estrada para Valfenda aguarda![/i]\n\nAumente o conhecimento em 2.");
            Localization.ReplaceKey("CH2_CAVE_GOLD_INSPECT",
                "[i]Potes cheios de ouro antigo aguardam num nicho escuro perto da saída.[/i]");
            Localization.ReplaceKey("CH2_CAVE_GOLD_TEST",
                "[i]Você avalia se há tempo para esconder o tesouro sem atrair mais inimigos.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_CAVE_GOLD_PASS",
                "[i]O ouro fica bem enterrado para a volta — sorte rara nessas estradas.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_CAVE_GOLD_FAIL",
                "[i]Um pote rola pela pedra e ecoa longe na ravina.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");

            // Extras 3-7 jogadores (zero Lore)
            Localization.ReplaceKey("CH2_HOLLOW_GOBLINS_INSPECT",
                "[i]Goblins espreitam sob as raízes úmidas esperando o erro dos viajantes.[/i]");
            Localization.ReplaceKey("CH2_HOLLOW_GOBLINS_TEST",
                "[i]Você avança firme para espantá-los da borda da dolina.[/i]\n\nTeste " + GlyphMight + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH2_HOLLOW_GOBLINS_PASS",
                "[i]As criaturas recuam chiando para dentro da névoa.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_HOLLOW_GOBLINS_FAIL",
                "[i]Um assobio agudo chama mais vultos do fundo do buraco.[/i]\n\nAumente a ameaça em 1. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_HOLLOW_TRACKS_INSPECT",
                "[i]Marcas recentes indicam onde outros grupos fugiram da chuva.[/i]");
            Localization.ReplaceKey("CH2_HOLLOW_TRACKS_TEST",
                "[i]Você estuda o desvio seguro ao redor da encosta.[/i]\n\nTeste " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH2_HOLLOW_TRACKS_PASS",
                "[i]O grupo ganha fôlego seguindo pelo chão firme.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_HOLLOW_TRACKS_FAIL",
                "[i]O atalho termina em pedras soltas.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH2_DEEP_WOODS_CACHE_INSPECT",
                "[i]Um saco impermeável ficou escondido sob o musgo do tronco.[/i]");
            Localization.ReplaceKey("CH2_DEEP_WOODS_CACHE_TEST",
                "[i]Você abre os fechos enferrujados sem fazer barulho.[/i]\n\nTeste " + GlyphAgility + "; 1.");
            Localization.ReplaceKey("CH2_DEEP_WOODS_CACHE_PASS",
                "[i]Você encontra faixas secas e ervas aromáticas.[/i]\n\nGanhe 2 inspirações. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_DEEP_WOODS_CACHE_FAIL",
                "[i]O saco está vazio e o atraso pesa.[/i]\n\nAumente a ameaça em 1. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH2_DEEP_WOODS_ORCS_INSPECT",
                "[i]Uma patrulha orc cruza a floresta em silêncio atrás de presas fáceis.[/i]");
            Localization.ReplaceKey("CH2_DEEP_WOODS_ORCS_TEST",
                "[i]Você tenta desviar a patrulha com um sinal falso entre os troncos.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH2_DEEP_WOODS_ORCS_PASS",
                "[i]A patrulha segue para o lado oposto da trilha.[/i]\n\nReduza a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_DEEP_WOODS_ORCS_FAIL",
                "[i]Um capataz avista o grupo e ordena o avanço.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_RIDGE_WARGS_INSPECT",
                "[i]Cavaleiros montados em wargs vigiam as cristas da colina.[/i]");
            Localization.ReplaceKey("CH2_RIDGE_WARGS_TEST",
                "[i]Você aproveita a névoa para despistar os batedores.[/i]\n\nTeste " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH2_RIDGE_WARGS_PASS",
                "[i]As feras perdem o cheiro na pedra molhada.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_RIDGE_WARGS_FAIL",
                "[i]Um uivo responde do topo do cume e os wargs descem correndo.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_RIDGE_VANTAGE_INSPECT",
                "[i]A saliência alta abriga do vento e revela as clareiras vizinhas.[/i]");
            Localization.ReplaceKey("CH2_RIDGE_VANTAGE_TEST",
                "[i]Você memoriza os melhores pontos de passagem.[/i]\n\nTeste " + GlyphWisdom + "; 1.");
            Localization.ReplaceKey("CH2_RIDGE_VANTAGE_PASS",
                "[i]A rota mais calma fica evidente lá de cima.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_RIDGE_VANTAGE_FAIL",
                "[i]O nevoeiro fecha de súbito sobre o penhasco.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH2_GLADE_FLOWERS_INSPECT",
                "[i]Um breve raio de calma repousa sobre o tapete de flores silvestres.[/i]");
            Localization.ReplaceKey("CH2_GLADE_FLOWERS_PASS",
                "[i]Um instante de silêncio renova o fôlego da Companhia.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 2. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH2_GLADE_AMBUSH_INSPECT",
                "[i]O silêncio repentino dos pássaros denuncia perigo entre os arbustos.[/i]");
            Localization.ReplaceKey("CH2_GLADE_AMBUSH_TEST",
                "[i]Você reage depressa e avança contra a sombra mais próxima.[/i]\n\nTeste " + GlyphMight + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH2_GLADE_AMBUSH_PASS",
                "[i]Os emboscadores fogem sem conseguir ferir ninguém.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_GLADE_AMBUSH_FAIL",
                "[i]As flechas sibilam pela campina.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de ameaça.");

            Localization.ReplaceKey("CH2_BATTLEFIELD_RELIC_INSPECT",
                "[i]Entre os escudos rachados jaz um velho cantil de viagem e um brasão esquecido.[/i]");
            Localization.ReplaceKey("CH2_BATTLEFIELD_RELIC_TEST",
                "[i]Você examina o brasão antes que a chuva o esconda outra vez.[/i]\n\nTeste " + GlyphWisdom + "; 1.");
            Localization.ReplaceKey("CH2_BATTLEFIELD_RELIC_PASS",
                "[i]O passado desses guerreiros reforça a coragem do grupo.[/i]\n\nGanhe 2 inspirações. Reduza a ameaça em 1. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH2_BATTLEFIELD_RELIC_FAIL",
                "[i]O peso do campo de batalha abala seu ânimo.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH2_BATTLEFIELD_URUK_INSPECT",
                "[i]Guerreiros altos e sombrios vasculham o campo antigo.[/i]");
            Localization.ReplaceKey("CH2_BATTLEFIELD_URUK_TEST",
                "[i]Você se esgueira pelas ruínas para contornar a tropa.[/i]\n\nTeste " + GlyphAgility + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH2_BATTLEFIELD_URUK_PASS",
                "[i]Eles seguem adiante sem notar a Companhia.[/i]\n\nReduza a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_BATTLEFIELD_URUK_FAIL",
                "[i]A guarda inimiga avança erguendo lâminas escuras.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de ameaça.");

            // Avisos de spawn de inimigos
            Localization.ReplaceKey("CH2_SPAWN_GOBLINS",
                "[i]Goblins batedores saem das moitas encharcadas![/i]");
            Localization.ReplaceKey("CH2_SPAWN_PIT_GOBLINS",
                "[i]Goblins do fosso emergem do lamaçal chiando![/i]");
            Localization.ReplaceKey("CH2_SPAWN_WARGS",
                "[i]Wargs famintos irrompem na trilha atraídos pelo cheiro dos pôneis![/i]");
            Localization.ReplaceKey("CH2_SPAWN_RUFFIANS",
                "[i]Bandidos armados saltam de trás dos muros em ruínas![/i]");
            Localization.ReplaceKey("CH2_SPAWN_SPIDER",
                "[i]Uma aranha gigante desce das teias bloqueando a mata![/i]");
            Localization.ReplaceKey("CH2_SPAWN_SHADOWMAN",
                "[i]Um homem da sombra materializa-se em meio à névoa fria![/i]");
            Localization.ReplaceKey("CH2_SPAWN_WIGHT",
                "[i]Um espectro antigo ergue-se das lápides de pedra![/i]");
            Localization.ReplaceKey("CH2_SPAWN_ORCS",
                "[i]Orcs avançam das sombras em busca do grupo![/i]");
            Localization.ReplaceKey("CH2_SPAWN_TROLLS",
                "[i]Tom, Bert e William avançam pela clareira da fogueira![/i]");
            Localization.ReplaceKey("CH2_SPAWN_FLANK_WARGS",
                "[i]Feras rondando a fogueira se juntam ao cerco dos trolls![/i]");

            // Marcos de Ameaça
            Localization.ReplaceKey("CH2_THREAT_INFO_M1",
                "[i]Passos pesados e grunhidos ecoam na floresta chuvosa — algo colossal ronda os desgarrados da Companhia.[/i]");
            Localization.ReplaceKey("CH2_THREAT_INFO_M2",
                "[i]Uivos e marchas fecham a Estrada do Leste conforme os perseguidores se aproximam da clareira.[/i]");
            Localization.ReplaceKey("CH2_THREAT_M1_SPAWN",
                "[i]Um uivo rasga a tempestade! Montadores de warg — batedores avançados de Azog — chegam pelo oeste seguindo os rastros da Companhia.[/i]");
            Localization.ReplaceKey("CH2_THREAT_M2_SPAWN",
                "[i]A perseguição aperta! Guerreiros uruk cercam a estrada perto da clareira dos trolls.[/i]");

            // Evento Pego no Saco dos Trolls (area isolada na Toca dos Trolls)
            Localization.ReplaceKey("CH2_ABDUCT_REMOVE_1",
                "[i]{0} ouve um galho estalar sob a chuva e, antes que possa gritar, um braço colossal de troll o(a) agarra pelas costas e o(a) enfia num saco de estopa fedorento! A escuridão toma conta enquanto passos pesados o(a) arrastam mata adentro.[/i]\n\nSe não houver escuridão no espaço de {0}, coloque uma ficha de escuridão nele. Então, [b]remova {0} do mapa[/b].");
            Localization.ReplaceKey("CH2_ABDUCT_REMOVE_2",
                "[i]{0} ouve um galho estalar sob a chuva e um braço colossal de troll o(a) agarra pelas costas! {1} corre para ajudar, mas outro gigante surge da névoa e enfia ambos em sacos de estopa, arrastando-os mata adentro.[/i]\n\nSe não houver escuridão no espaço de {0}, coloque uma ficha de escuridão nele. Então, [b]remova {0} e {1} do mapa[/b].");
            Localization.ReplaceKey("CH2_ABDUCT_WAKE_1",
                "[i]{0} desperta dentro da boca fétida da toca dos trolls, ainda dentro do saco junto a caixotes saqueados. Logo fora da caverna, o clarão vermelho das chamas dança entre as pedras.[/i]\n\nColoque a peça [b]{1}[/b] conforme indicado. Então, coloque [b]{0}[/b] no espaço indicado.");
            Localization.ReplaceKey("CH2_ABDUCT_WAKE_2",
                "[i]{0} e {1} despertam dentro da boca fétida da toca dos trolls, ainda amarrados em sacos junto a caixotes saqueados. Logo fora da caverna, o clarão vermelho das chamas dança entre as pedras.[/i]\n\nColoque a peça [b]{2}[/b] conforme indicado. Então, coloque [b]{0}[/b] e [b]{1}[/b] no espaço indicado.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_PLACE",
                "As cordas grossas dos sacos ainda prendem os prisioneiros na entrada da toca.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_INSPECT",
                "[i]Os sacos de estopa cheiram a carneiro cru e cinzas. Lá fora, os gigantes brigam alto perto do fogo — esta pode ser sua única chance de se libertar.[/i]");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_TEST_A",
                "[i]Você tenta alcançar sua faca e rasgar as cordas sem fazer ruído.[/i]\n\nTeste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_TEST_B",
                "[i]Você engrossa a voz imitando os trolls lá fora para jogar um contra o outro enquanto desliza para fora do saco.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_PASS_A",
                "[i]A estopa rasga em silêncio e você se põe de pé na sombra da caverna, pronto para surpreender os gigantes por trás.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_FAIL_A",
                "[i]O nó aperta ainda mais contra seu braço quando você se debate no escuro.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 1.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_PASS_B",
                "[i]\"Quem falou isso?!\" — enquanto Tom e Bert se empurram diante da fogueira, você escorrega livre do saco com informações preciosas sobre a clareira.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH2_ABDUCT_SACK_FAIL_B",
                "[i]Um grunhido grave responde perto da entrada da toca e o chão treme com passos pesados.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");

            // Final alternativo por Ameaça
            Localization.ReplaceKey("CH2_ENDING_THREAT_FALLBACK",
                "[i]No limite da exaustão, Gandalf irrompe entre as pedras e o sol transforma os trolls em estátuas antes do golpe fatal. Mas os batedores se aproximam rápido demais: a Companhia foge sem tempo para saquear a toca.[/i]");

            // Eventos de rodada
            Localization.ReplaceKey("CH2_ROUND_RAIN",
                "[i]A chuva engrossa e transforma a Estrada do Leste em um rio de lama.[/i]");
            Localization.ReplaceKey("CH2_ROUND_DISTANT_FIRE",
                "[i]Um clarão avermelhado pulsa além dos troncos molhados em meio à névoa.[/i]");
            Localization.ReplaceKey("CH2_ROUND_DAWN_SKY",
                "[i]Uma faixa cinza-prateada surge bem devagar no horizonte leste.[/i]");
            Localization.ReplaceKey("CH2_ROUND_CAVE_MORNING",
                "[i]A manhã finalmente rompe sobre as estátuas de pedra — resta saquear a toca antes que os perseguidores cheguem.[/i]");

            // Fallback de terrenos
            Localization.ReplaceKey("CH2_TERRAIN_CHEST",
                "[b]Baú[/b]\n\n[i]A entrada da toca guarda caixas e cofres saqueados pelos trolls.[/i]");
            Localization.ReplaceKey("CH2_DARKNESS_REMINDER",
                "[i]A escuridão pesa sobre este espaço; fique atento ao fim da rodada.[/i]");
        }
    }
}
