using FFG.Common;

namespace JimeMods
{
    /// <summary>
    /// Textos PT-BR do Capitulo 3 (9903 - Passagem Alta / Gigantes de Pedra):
    /// glifos Unicode nativos, narrativa conectada entre Caps. 1-4, zero regras
    /// amarelas e sem explicacao de regras basicas do manual.
    /// </summary>
    internal static class Chapter3Localization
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
            // Metadados da aventura 9903 (MapRoom, RestScene e HUD)
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_3_NAME", "Passagem Alta");
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_3_LOC", "Montanhas Sombrias");
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_3_REST",
                "[i]Atrás da rachadura selada e das nuvens geladas da Passagem Alta, o chão de pedra range sob os pés da Companhia. O abrigo da montanha se abre em túneis úmidos e ecoantes — onde o calor de Valfenda agora parece apenas uma lembrança distante.[/i]");

            // Chefe nomeado do Ato 3
            Localization.ReplaceKey("CH3_ENEMY_GOBLIN_FOREMAN", "Capataz da Fenda");

            // Objetivos brancos no HUD
            Localization.ReplaceKey("CH3_OBJ_ACT1_SEARCH",
                "Cruze a Passagem Alta e encontre um abrigo contra a tempestade.");
            Localization.ReplaceKey("CH3_OBJ_ACT2_SHELTER",
                "Proteja o acampamento na gruta e investigue a rachadura no fundo.");
            Localization.ReplaceKey("CH3_OBJ_ACT3_SEAL",
                "Sele a rachadura ({0}/{1}) ou derrote o Capataz da Fenda.");

            // Introducao, heranca entre capitulos e evento de abertura com selecao de heroi
            Localization.ReplaceKey("CH3_INTRO_NARRATIVE",
                "[i]As noites tranquilas de Valfenda ficaram abaixo das nuvens. Com as letras lunares do mapa ainda frescas na memória, a Companhia escala a Passagem Alta sob ventos cortantes e chuva gelada.\n\nNo horizonte de pedra negra, trovões não soam como tempestade comum — e pedregulhos imensos ecoam pelo vale como passos pesados.[/i]");
            Localization.ReplaceKey("CH3_PLACE_HEROES_START",
                "[i]A vereda estreita sobe entre paredões úmidos e desabamentos recentes. Pontes antigas, arroios gelados e ruínas partidas disputam o caminho acima das nuvens.[/i]\n\nColoque os heróis conforme indicado. Cada herói [b]examina 2[/b].\n\n[b]Objetivo atualizado:[/b] Cruze a Passagem Alta e encontre um abrigo contra a tempestade.");

            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_PROMPT",
                "[i]A lâmina antiga trazida da toca dos trolls emana um brilho pálido quando o vento sopra do topo das montanhas. A Companhia debate como usar esse presságio.[/i]");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_BTN_SCOUT",
                "Erguer a lâmina contra a neblina (" + GlyphWisdom + ")");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_BTN_STEADY",
                "Manter o aço embainhado e apressar a marcha");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_TEST",
                "Um herói com a memória da toca testa " + GlyphWisdom + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_PASS",
                "[i]O fulgor azulado revela fendas seguras na rocha e sombras que recuam diante da luz antiga.[/i]\n\nReduza a ameaça em 2. Cada herói ganha 1 inspiração.");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_PASS_SCOUT",
                "[i]O fulgor azulado revela fendas seguras na rocha e sombras que recuam diante da luz antiga.[/i]\n\nCada herói ganha 1 inspiração e [b]examina 1[/b] adicional na preparação.");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_FAIL",
                "[i]A luz atrai olhares distantes no nevoeiro antes de se apagar sob a chuva.[/i]\n\nAumente a ameaça em 1.");
            Localization.ReplaceKey("CH3_CARRYOVER_GONDOLIN_STEADY",
                "[i]Com disciplina silenciosa, o grupo evita alarde enquanto ganha fôlego na subida.[/i]\n\nCada herói ganha 1 inspiração.");

            Localization.ReplaceKey("CH3_CARRYOVER_PETRIFIED",
                "[i]Os ecos do triunfo ao amanhecer na Capa dos Trolls correm entre os viajantes: ninguém duvida mais da calma da Companhia sob pressão.[/i]\n\nCada herói ganha 1 inspiração e [b]examina 1[/b] adicional.");
            Localization.ReplaceKey("CH3_CARRYOVER_SLAIN_TEST",
                "[i]A luta feroz contra os trolls deixou cicatrizes duras — e os passos pesados na neblina trazem lembranças amargas daquela noite.[/i]\n\nUm herói testa " + GlyphSpirit + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_CARRYOVER_SLAIN_PASS",
                "[i]Você transforma a lembrança da batalha em firmeza para enfrentar a montanha.[/i]\n\nCada herói ganha 1 inspiração.");
            Localization.ReplaceKey("CH3_CARRYOVER_SLAIN_FAIL",
                "[i]A fadiga antiga pesa sobre os ombros antes mesmo do próximo trovão.[/i]\n\nEscolha um herói para sofrer 1 " + GlyphFear + " virado para baixo.");
            Localization.ReplaceKey("CH3_CARRYOVER_SLAIN_CHOOSE",
                "Selecione o herói que sofre 1 " + GlyphFear + " virado para baixo.");

            Localization.ReplaceKey("CH3_CARRYOVER_PENALTY_TEST",
                "[i]A fuga apressada da Capa dos Trolls custou suprimentos e deixou batedores no encalço da Companhia até as encostas.[/i]\n\nAumente a ameaça em 2. Um herói testa " + GlyphAgility + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH3_CARRYOVER_PENALTY_PASS",
                "[i]As trilhas falsas despistam quem os seguia abaixo das nuvens.[/i]\n\nReduza a ameaça em 1.");
            Localization.ReplaceKey("CH3_CARRYOVER_PENALTY_FAIL",
                "[i]Marcas recentes na lama denunciam a direção da subida.[/i]\n\nEscolha um herói para sofrer 1 " + GlyphDamage + " virado para baixo.");
            Localization.ReplaceKey("CH3_CARRYOVER_PENALTY_CHOOSE",
                "Selecione o herói que sofre 1 " + GlyphDamage + " virado para baixo.");

            Localization.ReplaceKey("CH3_CARRYOVER_SUPPLIES_BONUS",
                "[i]As mantas da carroça de Gandalf e os arreios salvos na floresta dos trolls mantêm a carga enxuta e a tropa aquecida sob o vento.[/i]\n\nCada herói ganha 1 inspiração e [b]examina 1[/b] adicional na preparação.");

            Localization.ReplaceKey("CH3_OPENING_SELECT_HERO",
                "[i]O Primeiro Trovão dos Gigantes! Um estrondo ensurdecedor parte uma laje sobre a trilha e derruba pedregulhos rolando em direção ao grupo.[/i]\n\nEscolha o herói que toma a frente do grupo.");
            Localization.ReplaceKey("CH3_OPENING_CHOICE_PROMPT",
                "[i]{0} avança sob a chuva de cascalho. Qual será a conduta na subida?[/i]");
            Localization.ReplaceKey("CH3_OPENING_BTN_BRACE",
                "Segurar a encosta e proteger os companheiros (" + GlyphMight + ")");
            Localization.ReplaceKey("CH3_OPENING_BTN_PATH",
                "Ler a queda das pedras e traçar desvio (" + GlyphAgility + ")");
            Localization.ReplaceKey("CH3_OPENING_TEST_A",
                "{0} testa " + GlyphMight + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH3_OPENING_PASS_A",
                "[i]{0} firma o pé na laje e ampara a corda guia enquanto todos atravessam intactos.[/i]\n\n{0} ganha 2 inspirações. Os demais heróis ganham 1 inspiração.");
            Localization.ReplaceKey("CH3_OPENING_FAIL_A",
                "[i]A rocha cede sob o impacto e o eco desperta vigias ocultos nas cavernas.[/i]\n\n{0} sofre 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");
            Localization.ReplaceKey("CH3_OPENING_TEST_B",
                "{0} testa " + GlyphAgility + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH3_OPENING_PASS_B",
                "[i]{0} encontra uma curva protegida sob um saliente que encurta o caminho para o alto.[/i]\n\nReduza a ameaça em 2. {0} ganha 1 inspiração.");
            Localization.ReplaceKey("CH3_OPENING_PASS_B_SCOUT",
                "[i]{0} encontra uma curva protegida sob um saliente que encurta o caminho para o alto.[/i]\n\n{0} ganha 1 inspiração. Cada herói [b]examina 1[/b] adicional na preparação.");
            Localization.ReplaceKey("CH3_OPENING_FAIL_B",
                "[i]O desvio expõe o grupo a rajadas geladas e atrasa a escalada.[/i]\n\n{0} sofre 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_PLACE_DARKNESS",
                "[i]Uma sombra úmida e fria se estende sobre a pedra.[/i]\n\nColoque uma ficha de escuridão conforme indicado.");
            Localization.ReplaceKey("CH3_DARKNESS_REMINDER",
                "[i]A escuridão da montanha abafa luzes e sons. Remova-a ao concluir o desafio ligado a esta área.[/i]");
            Localization.ReplaceKey("CH3_ACT2_BANNER",
                "[i]As marcas de abrigo e os restos de fogueira apontam para uma fenda seca além das encostas. Encontre a entrada da caverna antes que a tempestade piore.[/i]");
            Localization.ReplaceKey("CH3_ACT3_BANNER",
                "[i]O chão da gruta estremece! Uma rachadura negra se abre no fundo, e tambores graves sobem das profundezas da montanha.[/i]");
            Localization.ReplaceKey("CH3_HINT_LANDMARK_FMT",
                "[i]Entre os ecos do vento, a rota mais segura segue além {0}.[/i]");
            Localization.ReplaceKey("CH3_HINT_NEAR_OBJECTIVE",
                "[i]Uma corrente de ar morno e cheiro de fuligem denunciam que o abrigo na encosta está bem perto.[/i]");

            // Mecanica assinatura: Desmoronamento / Terreno colapsavel
            Localization.ReplaceKey("CH3_COLLAPSE_WARNING",
                "[i]As silhuetas colossais dos Gigantes de Pedra erguem um paredão inteiro sobre o abismo e o arremessam contra a serra! A peça {0} estala e começa a ruir sob a tempestade![/i]");
            Localization.ReplaceKey("CH3_COLLAPSE_EVACUATE",
                "[i]Retire a peça {0} do tabuleiro e descarte qualquer ficha que ainda estivesse sobre ela. Qualquer herói ali presente foge para um espaço explorado adjacente e sofre 1 " + GlyphDamage + " virado para baixo.[/i]");
            Localization.ReplaceKey("CH3_COLLAPSE_FALLBACK_SLIDE",
                "[i]Um deslizamento estrondoso varre as bordas da trilha, mas a encosta principal resiste.[/i]\n\nCada herói sofre 1 " + GlyphDamage + " virado para baixo. Prepare-se para invasores atraídos pelo barulho!");

            // Descricoes das 16 pecas de montanha
            Localization.ReplaceKey("CH3_TILE_DESC_START",
                "[i]Uma vereda pedregosa sobe entre líquens pálidos e sinais apagados de antigos viajantes.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_STONE_BRIDGE",
                "[i]Uma ponte de pedra arqueada cruza corredeiras violentas alimentadas pela neve derretida.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_RIDGE_RIVER",
                "[i]Um arroio gelado serpenteia por uma crista estreita, espalhando borrifos gelados na trilha.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_RAZOR_SPIRE",
                "[i]Um pináculo afiado corta o nevoeiro e oferece vista ampla das nuvens e dos desfiladeiros abaixo.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_STEEP_CRAGS",
                "[i]Paredões verticais obrigam a escalada por fendas úmidas e lajes escorregadias.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_WINDSWEPT",
                "[i]O vento uiva sem trégua sobre a laje exposta, ecoando trovões de colossos distantes.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_RUINED_BRIDGES",
                "[i]Passarelas partidas unem duas bordas do abismo, rangendo sob o peso da chuva.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_STATUE_RIDGE",
                "[i]Estátuas cobertas de musgo e rachaduras vigiam em silêncio uma curva sombria da cordilheira.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_SULPHUR_ROCKS",
                "[i]Vapores quentes e amarelados brotam entre rochas quebradas, encobrindo fendas profundas.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_SHELTER_MOUTH",
                "[i]Uma boca de caverna seca oferece abrigo contra o vendaval e espaço para reacender o fogo.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_GOBLIN_CRACK",
                "[i]Uma rachadura sinuosa no fundo da gruta desce para túneis escuros onde ecos metálicos ressoam.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_EXTRA_HIGH_PASS",
                "[i]O desfiladeiro elevado guarda vestígios de acampamentos e uma nascente turbulenta.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_EXTRA_CASTLE",
                "[i]Muralhas quebradas de uma fortaleza esquecida desafiam o vento nas alturas.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_EXTRA_GARRISON",
                "[i]Um posto de guarda arruinado ainda preserva caixotes cobertos de lodo e gelo.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_EXTRA_TOWER",
                "[i]A base de uma torre solitária desponta no nevoeiro como um farol apagado.[/i]");
            Localization.ReplaceKey("CH3_TILE_DESC_EXTRA_LAKE",
                "[i]Um lago negro de altitude permanece parado sob névoa baixa e fria.[/i]");

            // Encontros do nucleo (Place / Inspect / Buttons / Test / Pass / Fail)
            Localization.ReplaceKey("CH3_CAIRN_PLACE", "um marco de pedras empilhadas");
            Localization.ReplaceKey("CH3_CAIRN_INSPECT", "[i]Um pequeno amontoado de pedras assinala o início da subida antiga.[/i]");
            Localization.ReplaceKey("CH3_BTN_CHECK_CAIRN", "Ler as marcas");
            Localization.ReplaceKey("CH3_CAIRN_TEST", "Teste " + GlyphWisdom + " ou " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH3_CAIRN_PASS", "[i]Símbolos gravados indicam atalhos seguros acima do vento.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1.");
            Localization.ReplaceKey("CH3_CAIRN_FAIL", "[i]A chuva apagou quase toda a pedra; o tempo se perde.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_STONE_BRIDGE_PLACE", "uma ponte arqueada e escorregadia");
            Localization.ReplaceKey("CH3_STONE_BRIDGE_INSPECT", "[i]A correnteza castiga os pilares enquanto pegadas recentes desaparecem no outro lado.[/i]");
            Localization.ReplaceKey("CH3_BTN_CROSS_BRIDGE", "Atravessar sob vigília");
            Localization.ReplaceKey("CH3_STONE_BRIDGE_TEST", "Teste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_STONE_BRIDGE_PASS", "[i]Vocês cruzam sem ruído e identificam sinais frescos de passagem adiante.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_STONE_BRIDGE_FAIL", "[i]Pedras soltas denunciam a travessia e inimigos surgem entre as margens![/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_RIDGE_RIVER_PLACE", "um vau gelado na correnteza");
            Localization.ReplaceKey("CH3_RIDGE_RIVER_INSPECT", "[i]Um vulto agachado espreita entre os seixos do riacho, pronto para disparar.[/i]");
            Localization.ReplaceKey("CH3_BTN_FORD_RIVER", "Cruzar o arroio");
            Localization.ReplaceKey("CH3_RIDGE_RIVER_TEST", "Teste " + GlyphAgility + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH3_RIDGE_RIVER_PASS", "[i]O grupo alcança a outra margem firme e enxerga o próximo declive.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_RIDGE_RIVER_FAIL", "[i]A água arrasta os pés e flechas assobiam acima das pedras![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_RAZOR_SPIRE_PLACE", "um batedor abrigado no pináculo");
            Localization.ReplaceKey("CH3_RAZOR_SPIRE_INSPECT", "[i]Sob um manto rasgado, um viajante aponta para nuvens pesadas se acumulando atrás da crista.[/i]");
            Localization.ReplaceKey("CH3_BTN_SCOUT_SPIRE", "Sondar o horizonte");
            Localization.ReplaceKey("CH3_RAZOR_SPIRE_TEST", "Teste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH3_RAZOR_SPIRE_PASS", "[i]A visão do alto mostra uma abertura seca na encosta distante antes que a neblina feche.[/i]\n\nGanhe 1 de saber e uma pista valiosa.");
            Localization.ReplaceKey("CH3_RAZOR_SPIRE_FAIL", "[i]Um grito agudo desce das nuvens altas e uma sombra alada mergulha sobre o pico![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_DWARF_RELIC_PLACE", "um estojo de couro lacrado com runas");
            Localization.ReplaceKey("CH3_DWARF_RELIC_INSPECT", "[i]Escondido atrás de uma laje caída, um volume antigo traz selos dos anões de Erebor.[/i]");
            Localization.ReplaceKey("CH3_BTN_OPEN_RELIC", "Decifrar os selos");
            Localization.ReplaceKey("CH3_DWARF_RELIC_TEST", "Teste " + GlyphWisdom + " ou " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH3_DWARF_RELIC_PASS", "[i]As páginas contam a linhagem das antigas estradas e lendas da montanha — um tesouro de memória![/i]");
            Localization.ReplaceKey("CH3_DWARF_RELIC_FAIL", "[i]A umidade trava o fecho de latão; será preciso tentar novamente.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_STEEP_CRAGS_PLACE", "teias tensas na fenda da rocha");
            Localization.ReplaceKey("CH3_STEEP_CRAGS_INSPECT", "[i]Fios prateados atravessam os paredões íngremes onde o gelo não alcança.[/i]");
            Localization.ReplaceKey("CH3_BTN_CLIMB_CRAGS", "Escalar com cuidado");
            Localization.ReplaceKey("CH3_STEEP_CRAGS_TEST", "Teste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_STEEP_CRAGS_PASS", "[i]O grupo alcança o patamar superior sem rasgar os fios nem acordar o ninho.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1.");
            Localization.ReplaceKey("CH3_STEEP_CRAGS_FAIL", "[i]Um fio se rompe e patas peludas despontam da fenda![/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_GIANTS_PLACE", "uma laje vibrante sob os trovões");
            Localization.ReplaceKey("CH3_GIANTS_INSPECT", "[i]Do outro lado do nevoeiro, dois vultos feitos de montanha arremessam rochas sobre a Passagem Alta![/i]");
            Localization.ReplaceKey("CH3_BTN_GIANTS_LISTEN", "Escutar o ritmo das pedras (" + GlyphWisdom + ")");
            Localization.ReplaceKey("CH3_BTN_GIANTS_DODGE", "Saltar entre as lajes (" + GlyphAgility + ")");
            Localization.ReplaceKey("CH3_GIANTS_TEST_A", "Teste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH3_GIANTS_TEST_B", "Teste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_GIANTS_PASS_A", "[i]Ao ler as rachaduras e o eco da encosta, você prevê cada arremesso e conduz o grupo em segurança![/i]\n\nReduza a ameaça em 2.");
            Localization.ReplaceKey("CH3_GIANTS_FAIL_A", "[i]O estrondo confunde os sentidos e um penhasco inteiro se parte ao lado![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");
            Localization.ReplaceKey("CH3_GIANTS_PASS_B", "[i]Saltos precisos cruzam a tempestade enquanto um novo ponto de referência surge além da neblina![/i]");
            Localization.ReplaceKey("CH3_GIANTS_FAIL_B", "[i]Uma pedra imensa quebra a beira da trilha e sacode toda a encosta![/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_RUINED_SPAN_PLACE", "tábuas partidas sobre o abismo");
            Localization.ReplaceKey("CH3_RUINED_SPAN_INSPECT", "[i]Vigotas úmidas balançam sobre um precipício sem fundo.[/i]");
            Localization.ReplaceKey("CH3_BTN_REPAIR_SPAN", "Firmar a travessia");
            Localization.ReplaceKey("CH3_RUINED_SPAN_TEST", "Teste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH3_RUINED_SPAN_PASS", "[i]As cordas travam as vigas a tempo de permitir uma passagem rápida.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_RUINED_SPAN_FAIL", "[i]A madeira range alto e cavaleiros sombrios respondem do outro lado![/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_STATUES_PLACE", "sentinelas de pedra cobertas de musgo");
            Localization.ReplaceKey("CH3_STATUES_INSPECT", "[i]Duas figuras antigas guardam uma passagem fria cercada por sombras imóveis.[/i]");
            Localization.ReplaceKey("CH3_BTN_STATUES_DECIPHER", "Estudar a inscrição (" + GlyphWisdom + ")");
            Localization.ReplaceKey("CH3_BTN_STATUES_PUSH", "Afastar a escuridão (" + GlyphSpirit + ")");
            Localization.ReplaceKey("CH3_STATUES_TEST_A", "Teste " + GlyphWisdom + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH3_STATUES_TEST_B", "Teste " + GlyphSpirit + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_STATUES_PASS_A", "[i]Os entalhes descrevem uma fenda seca usada por batedores antigos em noites de tormenta.[/i]\n\nReduza a ameaça em 1.");
            Localization.ReplaceKey("CH3_STATUES_FAIL_A", "[i]Um sussurro gelado responde do meio do musgo![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");
            Localization.ReplaceKey("CH3_STATUES_PASS_B", "[i]A sombra recua diante da coragem do grupo e revela segredos esquecidos.[/i]\n\nGanhe 1 inspiração.");
            Localization.ReplaceKey("CH3_STATUES_FAIL_B", "[i]Um frio de túmulo invade o vale e vultos erguem lâminas enferrujadas![/i]\n\nSofra 2 " + GlyphFear + " virados para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_SULPHUR_PLACE", "uma fenda quente soltando vapor");
            Localization.ReplaceKey("CH3_SULPHUR_INSPECT", "[i]O vapor de enxofre aquece o rosto, mas algo se move sob as pedras quentes.[/i]");
            Localization.ReplaceKey("CH3_BTN_PROBE_SULPHUR", "Sondar a fumaça");
            Localization.ReplaceKey("CH3_SULPHUR_TEST", "Teste " + GlyphWit + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH3_SULPHUR_PASS", "[i]Você evita a bolsa de gás e identifica correntes de ar que sobem de cavernas imensas.[/i]\n\nGanhe 1 inspiração.");
            Localization.ReplaceKey("CH3_SULPHUR_FAIL", "[i]A fumaça se fecha de repente e um vulto escuro escorrega atrás da neblina![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_PONY_BAGGAGE_PLACE", "alforjes e mantimentos junto aos pôneis");
            Localization.ReplaceKey("CH3_PONY_BAGGAGE_INSPECT", "[i]Assustados com o vento, os animais se enroscaram na entrada da gruta com fardos preciosos.[/i]");
            Localization.ReplaceKey("CH3_BTN_SECURE_BAGGAGE", "Acalmar e amarrar carga");
            Localization.ReplaceKey("CH3_PONY_BAGGAGE_TEST", "Teste " + GlyphSpirit + " ou " + GlyphAgility + "; 1.");
            Localization.ReplaceKey("CH3_PONY_BAGGAGE_PASS", "[i]As rédeas são presas em lugar seco e as provisões ficam intactas para o resto da viagem.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_PONY_BAGGAGE_FAIL", "[i]Um relincho ecoa longe pela pedra molhada.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_SHELTER_CAMP_PLACE", "o abrigo seco na boca da gruta");
            Localization.ReplaceKey("CH3_SHELTER_CAMP_INSPECT", "[i]Longe do vendaval, um canto seco convida o grupo a acender uma fogueira baixa e vigiar a parede do fundo.[/i]");
            Localization.ReplaceKey("CH3_BTN_REST_SHELTER", "Acender abrigo");
            Localization.ReplaceKey("CH3_SHELTER_CAMP_PASS", "[i]O calor alivia os ossos, mas ao longe uma linha fina de escuridão estala na rocha ao fundo da caverna...[/i]\n\nGanhe 1 inspiração.");

            // Rachadura dos Orcs (Ato 3: Emboscada + Barricada ou derrota do Capataz)
            Localization.ReplaceKey("CH3_CRACK_PLACE", "a rachadura negra no fundo da caverna");
            Localization.ReplaceKey("CH3_CRACK_INSPECT", "[i]Vozes ásperas e tinidos de correntes ecoam além da fresta! É preciso agir antes que a horda inunde a gruta.[/i]");
            Localization.ReplaceKey("CH3_BTN_CRACK_BRACE", "Preparar emboscada e travar a fresta (" + GlyphWit + ")");
            Localization.ReplaceKey("CH3_BTN_CRACK_CHARGE", "Avançar de pronto contra a fenda");
            Localization.ReplaceKey("CH3_CRACK_BRACE_TEST", "Teste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH3_CRACK_AMBUSH_BRACE", "[i]Armadilhas improvisadas atrasam os primeiros batedores enquanto o Capataz da Fenda ruge lá dentro![/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_CRACK_AMBUSH_START", "[i]A rachadura escancara e goblins famintos jorram da montanha atrás do Capataz da Fenda![/i]\n\nAumente a ameaça em 2.");
            Localization.ReplaceKey("CH3_BARRICADE_INSPECT", "[i]Empilhe rochas pesadas para selar a fresta ou elimine o Capataz da Fenda em combate![/i]");
            Localization.ReplaceKey("CH3_BTN_WORK_BARRICADE", "Reforçar barricada (" + GlyphAction + ")");
            Localization.ReplaceKey("CH3_BARRICADE_PROMPT", "Um herói testa " + GlyphMight + " ou " + GlyphWit + " para travar a rachadura.\nQuantos " + GlyphSuccess + " foram obtidos?");
            Localization.ReplaceKey("CH3_BARRICADE_PROGRESS_PASS", "[i]Pedras enormes encaixam na entrada da fresta e reduzem a pressão inimiga![/i]\n\nReduza a ameaça em 1.");
            Localization.ReplaceKey("CH3_BARRICADE_PROGRESS_FAIL", "[i]Garras e ganchos empurram a barreira de volta![/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 2.");
            Localization.ReplaceKey("CH3_BARRICADE_COMPLETE", "[i]Com um último estrondo, a rocha trava a rachadura! A Companhia recua para a saída leste antes que mais orcs alcancem a superfície.[/i]");
            Localization.ReplaceKey("CH3_FOREMAN_DEFEATED_COMBAT", "[i]Quando o Capataz da Fenda tomba, o pânico toma os invasores e um deslizamento fecha a fresta atrás deles![/i]");

            // Encontros extras 3-7 jogadores (ZERO Lore)
            Localization.ReplaceKey("CH3_EXTRA_SCOUTS_PLACE", "olheiros à espreita na neve");
            Localization.ReplaceKey("CH3_EXTRA_SCOUTS_INSPECT", "[i]Batedores observam a subida por trás de pedras altas.[/i]");
            Localization.ReplaceKey("CH3_BTN_CONFRONT", "Avançar");
            Localization.ReplaceKey("CH3_EXTRA_SCOUTS_TEST", "Teste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_EXTRA_SCOUTS_PASS", "[i]Os vigias recuam sem dar alarme.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_EXTRA_SCOUTS_FAIL", "[i]Cornetas curtas ressoam pelo desfiladeiro![/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_EXTRA_PASS_RUINS_PLACE", "vestígios de acampamento antigo");
            Localization.ReplaceKey("CH3_EXTRA_PASS_RUINS_INSPECT", "[i]Restos de lenha seca se escondem sob o arco de pedra.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_PASS_RUINS_TEST", "Teste " + GlyphWisdom + " ou " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH3_EXTRA_PASS_RUINS_PASS", "[i]Suprimentos intactos renovam o fôlego do grupo.[/i]\n\nGanhe 2 inspirações.");
            Localization.ReplaceKey("CH3_EXTRA_PASS_RUINS_FAIL", "[i]Uma sombra silenciosa sobrevoa o desfiladeiro![/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_EXTRA_CASTLE_BANNER_PLACE", "um estandarte rasgado nas muralhas");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_BANNER_INSPECT", "[i]Insígnias antigas batem ao vento acima das ruínas.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_BANNER_TEST", "Teste " + GlyphWisdom + " ou " + GlyphSpirit + "; 1.");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_BANNER_PASS", "[i]O passado dessas pedras lembra antigos pactos contra a Sombra.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_BANNER_FAIL", "[i]O tecido podre se desfaz sob o vento gelado.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo.");

            Localization.ReplaceKey("CH3_EXTRA_CASTLE_URUKS_PLACE", "pegadas pesadas na muralha");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_URUKS_INSPECT", "[i]Guerreiros couraçados patrulham o pátio quebrado.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_URUKS_TEST", "Teste " + GlyphMight + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_URUKS_PASS", "[i]Vocês neutralizam o posto antes que o grupo seja cercado.[/i]\n\nReduza a ameaça em 2.");
            Localization.ReplaceKey("CH3_EXTRA_CASTLE_URUKS_FAIL", "[i]A patrulha ruge e investe entre as pedras![/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_EXTRA_GARRISON_CACHE_PLACE", "caixotes selados sob o gelo");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_CACHE_INSPECT", "[i]O posto de guarda guarda ferramentas e provisões esquecidas.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_CACHE_TEST", "Teste " + GlyphWit + " ou " + GlyphMight + "; 1.");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_CACHE_PASS", "[i]Cordas e mantas secas fortalecem a marcha.[/i]\n\nGanhe 2 inspirações.");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_CACHE_FAIL", "[i]Saqueadores escondidos atacam o abrigo![/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH3_EXTRA_GARRISON_WARGS_PLACE", "uivos próximos aos muros");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_WARGS_INSPECT", "[i]Olhos amarelos brilham entre as pedras da guarnição.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_WARGS_TEST", "Teste " + GlyphSpirit + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_WARGS_PASS", "[i]Tochas afastam a matilha para baixo da encosta.[/i]\n\nReduza a ameaça em 2.");
            Localization.ReplaceKey("CH3_EXTRA_GARRISON_WARGS_FAIL", "[i]Os wargs saltam sobre as pedras em alta velocidade![/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_EXTRA_TOWER_SIGNAL_PLACE", "cinzas frescas na torre partida");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_SIGNAL_INSPECT", "[i]Alguém tentou acender um sinal recente no topo da ruína.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_SIGNAL_TEST", "Teste " + GlyphWisdom + " ou " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_SIGNAL_PASS", "[i]Você apaga as brasas e impede que outros bandos sejam alertados.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração.");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_SIGNAL_FAIL", "[i]A fumaça escura denuncia sua posição![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo.");

            Localization.ReplaceKey("CH3_EXTRA_TOWER_TASK_PLACE", "um acampamento inimigo sob chicotes");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_TASK_INSPECT", "[i]Um capataz ordena vigias junto à escada partida.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_TASK_TEST", "Teste " + GlyphMight + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_TASK_PASS", "[i]A investida dispersa os inimigos sem estrépito.[/i]\n\nReduza a ameaça em 2.");
            Localization.ReplaceKey("CH3_EXTRA_TOWER_TASK_FAIL", "[i]O comandante aponta direto para o grupo![/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_EXTRA_LAKE_MIST_PLACE", "ondulações frias na névoa do lago");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_MIST_INSPECT", "[i]Água parada treme sem vento sob o nevoeiro denso.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_MIST_TEST", "Teste " + GlyphSpirit + " ou " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_MIST_PASS", "[i]O grupo contorna a margem silencioso sem perturbar as profundezas.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1.");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_MIST_FAIL", "[i]Algo sem nome se ergue sob a névoa fria do lago![/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 2.");

            Localization.ReplaceKey("CH3_EXTRA_LAKE_TROLL_PLACE", "pegadas enormes na beira da água");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_TROLL_INSPECT", "[i]Um troll das cavernas bebe na margem sob a sombra das rochas.[/i]");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_TROLL_TEST", "Teste " + GlyphMight + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_TROLL_PASS", "[i]O grupo desliza entre as pedras sem atrair o gigante.[/i]\n\nReduza a ameaça em 2.");
            Localization.ReplaceKey("CH3_EXTRA_LAKE_TROLL_FAIL", "[i]A criatura ergue um pedregulho e avança![/i]\n\nAumente a ameaça em 2.");

            // Marcos de ameaca (Fase da Sombra)
            Localization.ReplaceKey("CH3_THREAT_INFO_M1",
                "Os Gigantes de Pedra partem a encosta!");
            Localization.ReplaceKey("CH3_THREAT_INFO_M2",
                "Algo antigo desperta nas fendas da serra!");
            Localization.ReplaceKey("CH3_THREAT_M1_SPAWN",
                "[i]Aproveitando o tumulto da tempestade, cavaleiros wargs avançam pela encosta abaixo![/i]");
            Localization.ReplaceKey("CH3_THREAT_M2_SPAWN",
                "[i]As pedras tremem sob uma presença antiga que rasteja para fora das profundezas da montanha![/i]");

            // Anuncios de inimigos
            Localization.ReplaceKey("CH3_SPAWN_GOBLINS", "[i]Batedores goblins saltam por trás das rochas![/i]");
            Localization.ReplaceKey("CH3_SPAWN_ORCS", "[i]Orcs espreitavam na neblina gelada![/i]");
            Localization.ReplaceKey("CH3_SPAWN_RUFFIANS", "[i]Saqueadores desesperados fecham o caminho![/i]");
            Localization.ReplaceKey("CH3_SPAWN_WARGS", "[i]Wargs famintos correm pela neve fina![/i]");
            Localization.ReplaceKey("CH3_SPAWN_SPIDER", "[i]Uma aranha gigante desce silenciosa do paredão![/i]");
            Localization.ReplaceKey("CH3_SPAWN_WIGHT", "[i]Um espectro antigo desperta junto às estátuas![/i]");
            Localization.ReplaceKey("CH3_SPAWN_SHADOWMAN", "[i]Um vulto das trevas surge entre as nuvens de enxofre![/i]");
            Localization.ReplaceKey("CH3_SPAWN_HILL_TROLL", "[i]Um troll das colinas ruge ecoando entre as pedras![/i]");
            Localization.ReplaceKey("CH3_SPAWN_CAVE_TROLL", "[i]Um troll das cavernas avança entre os escombros![/i]");
            Localization.ReplaceKey("CH3_SPAWN_COLLAPSE_GOBLINS", "[i]Pelo vão aberto após o desmoronamento, goblins das profundezas escalam para a trilha![/i]");
            Localization.ReplaceKey("CH3_SPAWN_AMBUSH_FOREMAN", "[i]O Capataz da Fenda emerge entre archotes e chicotes![/i]");
            Localization.ReplaceKey("CH3_SPAWN_AMBUSH_GOBLINS", "[i]Uma enxurrada de goblins jorra da rachadura![/i]");
            Localization.ReplaceKey("CH3_SPAWN_URUKS", "[i]Guerreiros uruk reforçam a linha inimiga![/i]");
            Localization.ReplaceKey("CH3_SPAWN_FELL_BEAST", "[i]Asas negras cortam as nuvens acima da Passagem Alta![/i]");

            // Eventos atmosfericos de rodada
            Localization.ReplaceKey("CH3_ROUND_DISTANT_THUNDER",
                "[i]Trovões graves rolam de pico em pico. Sombras imensas se deslocam no nevoeiro distante.[/i]");
            Localization.ReplaceKey("CH3_ROUND_STONES_FALLING",
                "[i]Pedregulhos despencam acima das nuvens. A Passagem Alta está ficando instável — não demorem na encosta.[/i]");
            Localization.ReplaceKey("CH3_ROUND_NIGHT_SHELTER",
                "[i]A chuva engrossa fora da gruta, enquanto ecos metálicos vibram sob o piso de pedra.[/i]");
            Localization.ReplaceKey("CH3_ROUND_DRUMS_BELOW",
                "[i]Tambores batem rápido demais lá embaixo. Segurem a fresta antes que a montanha engula o grupo![/i]");

            // Desfechos e gancho para Cap. 4
            Localization.ReplaceKey("CH3_ENDING_VICTORY_HOOK",
                "[i]Deixando para trás o estrondo da rachadura selada, a Companhia respira ar puro na encosta leste. Ainda assim, ecos de tambores reverberam sob seus pés — a Cidade dos Goblins permanece viva logo abaixo, preparando o próximo confronto.[/i]");
            Localization.ReplaceKey("CH3_ENDING_THREAT_FALLBACK",
                "[i]Cercada pelo estrondo das rochas e pela maré de goblins saindo da fresta, a Companhia é arrastada para baixo dos paredões antes de conseguir selar a caverna. A escuridão das cavernas sob a montanha engole todos... mas a jornada segue![/i]");
        }
    }
}
