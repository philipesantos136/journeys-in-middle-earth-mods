using FFG.JIME;

namespace JimeMods
{
    /// <summary>
    /// Chaves de localizacao PT-BR do Capitulo 1 (9901 - Uma Festa Inesperada).
    /// Segue as convencoes oficiais de localization/main/pt: glifos Unicode privados,
    /// descricoes alinhadas a arte real dos tiles do Condado, sem regras basicas repetidas
    /// e sem regras amarelas no HUD.
    /// </summary>
    internal static class Chapter1Localization
    {
        private const string GlyphWisdom = "\uF460";
        private const string GlyphSpirit = "\uF461";
        private const string GlyphAgility = "\uF462";
        private const string GlyphMight = "\uF463";
        private const string GlyphLore = "\uF467";
        private const string GlyphFear = "\uF468";
        private const string GlyphDamage = "\uF469";
        private const string GlyphSuccess = "\uF46B";
        private const string GlyphWit = "\uF472";
        private const string GlyphFate = "\uF474";
        private const string GlyphAction = "\uF475";

        public static void RegisterAll()
        {
            // Campanha e metadados do capitulo
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_1_NAME", "Uma Festa Inesperada");
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_1_LOC", "Bolsão, Condado");
            Localization.ReplaceKey("ADVENTURE_UNEXPECTED_JOURNEY_1_REST", "Na Estrada do Condado");

            // Botoes contextuais no padrao oficial (prefixados com glifo de acao)
            Localization.ReplaceKey("CH1_BTN_ENTER_NOW", GlyphAction + " Entrar");
            Localization.ReplaceKey("CH1_BTN_TALK", GlyphAction + " Ouvir histórias");
            Localization.ReplaceKey("CH1_BTN_HELP_GARDEN", GlyphAction + " Ajudar na horta");
            Localization.ReplaceKey("CH1_BTN_MARKET_ASK", GlyphAction + " Perguntar pelos anões");
            Localization.ReplaceKey("CH1_BTN_MARKET_TRADE", GlyphAction + " Negociar provisões");
            Localization.ReplaceKey("CH1_BTN_GOSSIP_GARDEN", GlyphAction + " Falar de jardinagem");
            Localization.ReplaceKey("CH1_BTN_GOSSIP_RUMOR", GlyphAction + " Inventar um boato");
            Localization.ReplaceKey("CH1_BTN_QUIET_DWARVES", GlyphAction + " Acalmar os anões");
            Localization.ReplaceKey("CH1_BTN_LIFT_BARREL", GlyphAction + " Carregar barril");
            Localization.ReplaceKey("CH1_BTN_GUIDE_ORI", GlyphAction + " Indicar o caminho");
            Localization.ReplaceKey("CH1_BTN_SNEAK_FENCE", GlyphAction + " Escapulir pela cerca");
            Localization.ReplaceKey("CH1_BTN_DISTRACT", GlyphAction + " Despistar");
            Localization.ReplaceKey("CH1_BTN_GATHER", GlyphAction + " Recolher");
            Localization.ReplaceKey("CH1_BTN_FETCH_WAGON", GlyphAction + " Vasculhar carroça");
            Localization.ReplaceKey("CH1_BTN_ORGANIZE", GlyphAction + " Organizar banquete");
            Localization.ReplaceKey("CH1_BTN_SERVE_BARRELS", GlyphAction + " Trazer barris");
            Localization.ReplaceKey("CH1_BTN_CATCH_PLATES", GlyphAction + " Aparar louça");
            Localization.ReplaceKey("CH1_BTN_CALM_BOFUR", GlyphAction + " Acompanhar a música");
            Localization.ReplaceKey("CH1_BTN_SAVE_SILVER", GlyphAction + " Proteger a baixela");
            Localization.ReplaceKey("CH1_BTN_CHECK_PONIES", GlyphAction + " Acalmar os pôneis");
            Localization.ReplaceKey("CH1_BTN_CALM_WATCH", GlyphAction + " Despistar o vigia");
            Localization.ReplaceKey("CH1_BTN_CHAT_PICNIC", GlyphAction + " Conversar na clareira");
            Localization.ReplaceKey("CH1_BTN_FOLLOW_TRACKS", GlyphAction + " Examinar pegadas");
            Localization.ReplaceKey("CH1_BTN_ASK_CABIN", GlyphAction + " Bater à cabana");
            Localization.ReplaceKey("CH1_BTN_CALM_DOG", GlyphAction + " Acalmar o cão");
            Localization.ReplaceKey("CH1_BTN_HELP_DORI", GlyphAction + " Orientar o anão");
            Localization.ReplaceKey("CH1_BTN_CHECK_RUT", GlyphAction + " Vasculhar o sulco");
            Localization.ReplaceKey("CH1_BTN_ASK_FISHERMAN", GlyphAction + " Falar com o pescador");
            Localization.ReplaceKey("CH1_BTN_DISPEL_RUMOR", GlyphAction + " Desmentir o boato");
            Localization.ReplaceKey("CH1_BTN_TEND_FIRE", GlyphAction + " Acomodar junto ao fogo");
            Localization.ReplaceKey("CH1_BTN_GUARD_PANTRY", GlyphAction + " Conter a gula");
            Localization.ReplaceKey("CH1_BTN_STOP_NORI", GlyphAction + " Intervir na adega");
            Localization.ReplaceKey("CH1_BTN_CLEAR_HALL", GlyphAction + " Organizar o salão");
            Localization.ReplaceKey("CH1_BTN_SIGN", GlyphAction + " Assinar contrato");
            Localization.ReplaceKey("CH1_BTN_HESITATE", "Hesitar");
            Localization.ReplaceKey("CH1_BTN_VIEW_EXT", "Exterior");
            Localization.ReplaceKey("CH1_BTN_VIEW_INT", "Bolsão");

            // Objetivos do HUD (texto branco a esquerda; sem regras amarelas)
            Localization.ReplaceKey("CH1_OBJ_FIND_BAG_END", "Explore o Condado e encontre a Porta Verde de Bolsão.");
            Localization.ReplaceKey("CH1_OBJ_INTERIOR_PROGRESS", "Controle a festa inesperada em Bolsão ({0}/{1}).");
            Localization.ReplaceKey("CH1_OBJ_THORIN_CONTRACT", "Fale com Thorin e decida sobre o contrato.");
            Localization.ReplaceKey("CH1_HINT_LANDMARK_FMT",
                "[i]Pelo que os vizinhos apontam, o caminho até Bolsão segue além {0}.[/i]");
            Localization.ReplaceKey("CH1_HINT_NEAR_BAG_END",
                "[i]Os sinais de Gandalf estão frescos — a Porta Verde de Bolsão fica logo adiante![/i]");

            // Introducao e posicionamento inicial dos herois (padrao A1_M1_S1_INTRO_2)
            Localization.ReplaceKey("CH1_INTRO_NARRATIVE",
                "[i]O sol se põe sobre as colinas verdes do Condado. A pedido de Gandalf, vocês procuram uma casa discreta de porta redonda e verde onde uma reunião incomum está prestes a começar.\n\nSigam as pistas entre estradas, jardins e a praça da vila até Bolsão — e evitem os olhares curiosos da vizinhança.[/i]");
            Localization.ReplaceKey("CH1_OPENING_ARRIVAL_TEST",
                "[i]Ao dobrar a primeira curva de Hobbiton, {0} avista um grupo de hobbits curiosos fechando as janelas e cochichando sobre viajantes encapuzados.[/i]\n\n{0} testa " + GlyphWit + " ou " + GlyphSpirit + "; 1.");
            Localization.ReplaceKey("CH1_OPENING_ARRIVAL_PASS",
                "[i]Com um aceno simpático e passos leves, {0} dissipa qualquer desconfiança antes que o boato se espalhe pela vila.[/i]\n\nCada herói ganha 1 inspiração.");
            Localization.ReplaceKey("CH1_OPENING_ARRIVAL_FAIL",
                "[i]Cortinas se abrem atrás de vocês e olhares desconfiados acompanham a comitiva rua acima.[/i]\n\nAumente a ameaça em 1.");
            Localization.ReplaceKey("CH1_PLACE_HEROES_START",
                "[i]O caminho tortuoso de terra serpenteia entre árvores tranquilas na entrada do Condado.[/i]\n\nColoque os heróis conforme indicado. Cada herói [b]examina 2[/b].\n\n[b]Objetivo atualizado:[/b] Explore o Condado e encontre a Porta Verde de Bolsão.");

            // Descricoes ambientais ligadas diretamente a arte fisica de cada peca curada
            Localization.ReplaceKey("CH1_TILE_DESC_203A",
                "[i]O caminho tortuoso de terra segue entre árvores baixas e cercas gastas, com marcas recentes de botas e de uma velha carroça.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_300B",
                "[i]Casas bem-conservadas, bancas de feira e jardins cuidados dão vida à praça da vila. O burburinho aumenta quando viajantes de capa cruzam o largo.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_202A",
                "[i]Um chalé de telhado de palha recém-reformado e fileiras organizadas de cenouras, alface e beterrabas acompanham as cercas-vivas podadas.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_207A",
                "[i]Um riacho tranquilo serpenteia pela margem até uma pequena ponte de pedra e madeira por onde passam viajantes rumo à colina.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_303A",
                "[i]Árvores frutíferas carregadas margeiam uma escadaria de pedra que sobe da beira do rio em direção às moradias mais altas.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_302A",
                "[i]No alto da colina íngreme, a trilha tortuosa desemboca diante da famosa porta redonda pintada de verde — marcada pela runa luminosa de Gandalf.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_205B",
                "[i]Próximo a um celeiro antigo, uma pequena doca de madeira avança sobre a água mansa enquanto barcos descansam presos às cordas.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_304B",
                "[i]A beira-rio se abre num vasto campo de flores silvestres, com troncos empilhados e o som suave da correnteza.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_209B",
                "[i]Entre árvores altas e bem espaçadas surge uma cabana discreta, com fumaça fina subindo da chaminé.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_400A",
                "[i]Um córrego límpido desce a encosta verde, cortando trilhas usadas por carroceiros do Condado.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_204A",
                "[i]Encostas claras separam dois lagos calmos onde alguns hobbits gostam de pescar ao entardecer.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_102A",
                "[i]Pedras lisas em meio a uma clareira serena formam o recanto favorito dos vizinhos para piqueniques.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_103A",
                "[i]Um córrego raso corta a relva com um murmúrio alegre ao deslizar pelas pedras claras.[/i]");

            // Aliases de compatibilidade
            Localization.ReplaceKey("CH1_TILE_DESC_START",
                "[i]O caminho tortuoso de terra segue entre árvores baixas e cercas gastas na entrada do Condado.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_START_BASKET",
                "[i]Junto à cerca de madeira, uma cesta tombada exala cheiro de pão fresco e queijo recém-curado.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_VILLAGER",
                "[i]Um jardim bem cuidado acompanha o chalé de telhado de palha à beira da estrada.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_GANDALF_CLUE",
                "[i]Sulcos fundos de carroça e cinzas ainda mornas cruzam o caminho.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_BASKET",
                "[i]Atrás de uma sebe florida, mantimentos espalhados indicam a passagem apressada de um entregador.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_LOBELIA",
                "[i]Entre as árvores frutíferas da encosta, uma figura conhecida vigia cada forasteiro.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_EXTRA",
                "[i]Muros baixos de pedra e fileiras de hortas conduzem o caminho pela encosta do Condado.[/i]");
            Localization.ReplaceKey("CH1_TILE_DESC_BAG_END",
                "[i]No alto da colina surge enfim a porta redonda pintada de verde, marcada pela runa de Gandalf.[/i]");

            // Textos curtos de posicionamento de ficha (PLACE_PERSON / PLACE_SEARCH / PLACE_THREAT)
            Localization.ReplaceKey("CH1_MARKET_PLACE",
                "[i]Um feirante arruma cestas de queijos e repolhos perto das casas da praça.[/i]");
            Localization.ReplaceKey("CH1_GOSSIP_PLACE",
                "[i]Dois vizinhos debruçam-se na janela e apontam com desconfiança para a rua.[/i]");
            Localization.ReplaceKey("CH1_BRIDGE_DWARVES_PLACE",
                "[i]Dois anões ensopados discutem alto bem no meio da ponte sobre o riacho.[/i]");
            Localization.ReplaceKey("CH1_BARREL_PLACE",
                "[i]Um barril de cerveja escura tombou na cabeceira da ponte após passar uma carroça apressada.[/i]");
            Localization.ReplaceKey("CH1_LOST_DWARF_PLACE",
                "[i]Um jovem anão de capuz claro analisa um bilhete amassado sob as árvores frutíferas.[/i]");
            Localization.ReplaceKey("CH1_FENCE_SHORTCUT_PLACE",
                "[i]Uma passagem estreita entre arbustos acompanha a subida até a Porta Verde.[/i]");
            Localization.ReplaceKey("CH1_VILLAGER_PLACE",
                "[i]Um hobbit apoia o regador na cerca junto às fileiras de cenouras e beterrabas.[/i]");
            Localization.ReplaceKey("CH1_GANDALF_CLUE_PLACE",
                "[i]Uma fita cinzenta presa ao galho balança sobre marcas recentes na terra.[/i]");
            Localization.ReplaceKey("CH1_BASKET_PLACE",
                "[i]Uma cesta cheia de queijos, pães e geleias repousa caída junto à horta.[/i]");
            Localization.ReplaceKey("CH1_LOBELIA_PLACE",
                "[i]Lobélia Sacola-Bolseiro fecha o guarda-chuva no alto da escadaria e estreita os olhos.[/i]");
            Localization.ReplaceKey("CH1_EXTRA_SEARCH_PLACE",
                "[i]Botões soltos e um pequeno cachimbo quebrado apontam a subida da colina.[/i]");
            Localization.ReplaceKey("CH1_DOOR_PLACE",
                "[i]A Porta Verde de Bolsão aguarda no alto da encosta, marcada pela runa de Gandalf.[/i]");
            Localization.ReplaceKey("CH1_BOFUR_PLACE",
                "[i]Bofur e Bifur puxam bancos para perto da mesa e ensaiam uma cantoria estrondosa.[/i]");
            Localization.ReplaceKey("CH1_BILBO_TEA_PLACE",
                "[i]Uma bandeja com a baixela de prata de Bilbo equilibra-se perigosamente junto à despensa.[/i]");

            // Feira da Vila (300B - multi-escolha)
            Localization.ReplaceKey("CH1_MARKET_INSPECT",
                "[i]Na praça, um mercador fecha a barraca enquanto cochicha sobre visitantes barbudos que passaram perguntando por uma porta verde.[/i]");
            Localization.ReplaceKey("CH1_MARKET_TEST_A",
                "[i]Você puxa conversa discretamente para descobrir para onde foram os forasteiros.[/i]\n\nTeste " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH1_MARKET_TEST_B",
                "[i]Você negocia um pacote de tortas e queijos de primeira para acalmar a fome da reunião.[/i]\n\nTeste " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH1_MARKET_PASS_LORE",
                "[i]O feirante confirma que um grupo ruidoso de anões passou apressado perguntando pela casa de porta verde.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_MARKET_PASS_FOOD",
                "[i]Você consegue provisões excelentes por uma pechincha — a despensa de Bolsão vai agradecer.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_MARKET_FAIL",
                "[i]A negociação chama atenção demais e um cliente curioso começa a fazer perguntas.[/i]\n\nAumente a ameaça em 1.");

            // Vizinhos Fofoqueiros (300B - Ameaca multi-escolha)
            Localization.ReplaceKey("CH1_GOSSIP_INSPECT",
                "[i]Dois vizinhos espiam pela cerca das casas da praça: \"Quem são essas figuras de capuz andando a estas horas?\"[/i]");
            Localization.ReplaceKey("CH1_GOSSIP_TEST_A",
                "[i]Você desvia o assunto para o tamanho das abóboras do último festival da vila.[/i]\n\nTeste " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_GOSSIP_TEST_B",
                "[i]Você inventa uma história sobre uma entrega urgente de fogos de artifício no lado oposto da praça.[/i]\n\nTeste " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH1_GOSSIP_PASS",
                "[i]Satisfeitos com a explicação, os vizinhos recolhem-se para o chá e deixam a rua livre.[/i]\n\nReduza a ameaça em 1. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_GOSSIP_FAIL",
                "[i]As suspeitas só aumentam e logo a janela vizinha também se abre para espiar.[/i]\n\nAumente a ameaça em 2.");

            // Hobbit Jardineiro (202A - multi-escolha)
            Localization.ReplaceKey("CH1_VILLAGER_INSPECT",
                "[i]Entre os canteiros do chalé, o hobbit limpa o suor da testa: \"Anões encapuzados? Ah, talvez... se vocês souberem ouvir uma boa história.\"[/i]");
            Localization.ReplaceKey("CH1_VILLAGER_TEST_A",
                "[i]Você para junto à cerca e tenta conduzir a conversa sem despertar suspeitas.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_VILLAGER_TEST_B",
                "[i]Você ajuda a recolher os regadores e sacos de adubo para ganhar a simpatia do anfitrião.[/i]\n\nTeste " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH1_VILLAGER_PASS",
                "[i]O aldeão sorri satisfeito e aponta a curva certa da colina, contando detalhes úteis sobre a vizinhança.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_VILLAGER_PASS_HELP",
                "[i]Agradecido pela ajuda na horta, o hobbit oferece uma fatia quente de bolo de sementes para o caminho.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_VILLAGER_FAIL",
                "[i]O hobbit se empolga e desfia a árvore genealógica de metade da vila, tomando tempo precioso.[/i]\n\nAumente a ameaça em 1.");

            // Anoes na Ponte (207A - Ameaca)
            Localization.ReplaceKey("CH1_BRIDGE_DWARVES_INSPECT",
                "[i]Na ponte sobre o riacho, Dori e Nori discutem em voz alta qual caminho sobe até a colina enquanto ecos atravessam a vila.[/i]");
            Localization.ReplaceKey("CH1_BRIDGE_DWARVES_TEST",
                "[i]Você intervém depressa para abaixar os ânimos e conduzi-los em silêncio pela margem.[/i]\n\nTeste " + GlyphSpirit + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH1_BRIDGE_DWARVES_PASS",
                "[i]Com jeito firme e bom humor, você cala a discussão e os guia discretamente adiante.[/i]\n\nReduza a ameaça em 1. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_BRIDGE_DWARVES_FAIL",
                "[i]A voz grave dos anões ecoa sobre a água e faz cães latirem nas chácaras próximas.[/i]\n\nAumente a ameaça em 2.");

            // Barril Caido na Ponte (207A - Busca)
            Localization.ReplaceKey("CH1_BARREL_INSPECT",
                "[i]Um barril pesado de cerveja escura rolou da carroça junto à cabeceira da ponte. Levar um reserva pode poupar trabalho na adega de Bolsão.[/i]");
            Localization.ReplaceKey("CH1_BARREL_TEST",
                "[i]Você apoia os ombros na madeira úmida e tenta erguer o barril inteiro.[/i]\n\nTeste " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH1_BARREL_PASS",
                "[i]Você coloca o barril intacto em segurança — Dwalin e Balin ficarão muito mais fáceis de agradar.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_BARREL_FAIL",
                "[i]O barril escorrega sobre as pedras molhadas e atinge seu braço com força.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Descarte esta ficha de busca.");

            // Ori Perdido no Pomar (303A - Pessoa)
            Localization.ReplaceKey("CH1_LOST_DWARF_INSPECT",
                "[i]Debaixo das árvores frutíferas, Ori confere um bilhete rabiscado: \"Este é mesmo o caminho da casa de porta redonda?\"[/i]");
            Localization.ReplaceKey("CH1_LOST_DWARF_TEST",
                "[i]Você acalma o jovem anão e compara o bilhete com as referências da colina.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_LOST_DWARF_PASS",
                "[i]Ori agradece efusivamente e guarda uma anotação precisa sobre os atalhos da encosta.[/i]\n\nAumente o conhecimento em 1. Reduza a ameaça em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_LOST_DWARF_FAIL",
                "[i]Ori derruba uma cesta de maçãs da escadaria, fazendo um barulho embaraçoso.[/i]\n\nAumente a ameaça em 1.");

            // Atalho pela Cerca (302A - Busca)
            Localization.ReplaceKey("CH1_FENCE_SHORTCUT_INSPECT",
                "[i]Uma fresta discreta na cerca viva da colina permite contornar a trilha aberta e chegar rápido à porta.[/i]");
            Localization.ReplaceKey("CH1_FENCE_SHORTCUT_TEST",
                "[i]Você testa a passagem estreita tentando não quebrar galhos nem chamar atenção.[/i]\n\nTeste " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_FENCE_SHORTCUT_PASS",
                "[i]Você desliza pela sebe sem ruído e ganha vantagem preciosa na subida final.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_FENCE_SHORTCUT_FAIL",
                "[i]Galhos estalam alto e um gato assustado foge pelo jardim.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Descarte esta ficha de busca.");

            // Pista de Gandalf (203A - Busca)
            Localization.ReplaceKey("CH1_GANDALF_CLUE_INSPECT",
                "[i]Marcas no chão e uma fita presa ao galho indicam que o mago cinzento deixou um sinal discreto para retardatários.[/i]");
            Localization.ReplaceKey("CH1_GANDALF_CLUE_TEST",
                "[i]Você se abaixa para decifrar o sinal deixado pelo mago cinzento.[/i]\n\nTeste " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH1_GANDALF_CLUE_PASS",
                "[i]Você lê rapidamente a marca de Gandalf: os anões se espalharam pelas trilhas do Condado antes de seguir até a colina.[/i]\n\nAumente o conhecimento em 1. Ganhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_GANDALF_CLUE_FAIL",
                "[i]O sinal exige mais atenção do que o esperado, mas ainda assim aponta a direção certa.[/i]\n\nAumente a ameaça em 1. Ganhe 1 inspiração.");

            // Lobelia (303A - Ameaca)
            Localization.ReplaceKey("CH1_LOBELIA_INSPECT",
                "[i]Lobélia Sacola-Bolseiro ajusta o chapéu no alto da escadaria: \"O que forasteiros procuram por aqui, afinal?\"[/i]");
            Localization.ReplaceKey("CH1_LOBELIA_TEST",
                "[i]Você tenta distraí-la com conversa fiada antes que alerte os vizinhos.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_LOBELIA_PASS",
                "[i]Com muita lábia, você a envia para conferir uma suposta liquidação de talheres do outro lado da vila. A estrada da carroça fica muito menos vigiada.[/i]\n\nReduza a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_LOBELIA_FAIL",
                "[i]Lobélia desconfia ainda mais e começa a cochichar com os vizinhos da esquina.[/i]\n\nAumente a ameaça em 2.");

            // Cesta de Mantimentos (202A - Busca)
            Localization.ReplaceKey("CH1_BASKET_INSPECT",
                "[i]Uma cesta repleta de queijos, bolos e geleias caiu perto da horta. Recolhê-la pode salvar o jantar em Bolsão.[/i]");
            Localization.ReplaceKey("CH1_BASKET_TEST",
                "[i]Você tenta erguer e resgatar a cesta pesada sem espantar os animais por perto.[/i]\n\nTeste " + GlyphMight + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_BASKET_PASS",
                "[i]Você resgata os mantimentos intactos, prontos para reforçar a despensa de Bolsão.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_BASKET_FAIL",
                "[i]Um enxame de abelhas espanta você e um pônei faminto devora parte da cesta.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Descarte esta ficha de busca.");

            // Pista Extra (fallback)
            Localization.ReplaceKey("CH1_EXTRA_SEARCH_INSPECT",
                "[i]Há pequenos vestígios da passagem dos anões — botões perdidos, uma peça de cachimbo e resmungos distantes.[/i]");
            Localization.ReplaceKey("CH1_EXTRA_SEARCH_TEST",
                "[i]Você examina os vestígios deixados pela comitiva ao longo da trilha.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH1_EXTRA_SEARCH_PASS",
                "[i]Você recolhe mais detalhes sobre a estranha comitiva que subiu a colina.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_EXTRA_SEARCH_FAIL",
                "[i]Nada de útil desta vez, e o barulho chama atenção.[/i]\n\nAumente a ameaça em 1.");

            // Encontros exteriores extras (3..7 jogadores — ligados a arte de 205B, 304B, 209B, 400A, 204A)
            Localization.ReplaceKey("CH1_DOCK_PONIES_PLACE",
                "[i]Pôneis inquietos bufam presos à pequena doca perto do celeiro antigo.[/i]");
            Localization.ReplaceKey("CH1_DOCK_PONIES_INSPECT",
                "[i]Os pôneis da comitiva ameaçam soltar as cordas na doca e chamar atenção no celeiro.[/i]");
            Localization.ReplaceKey("CH1_DOCK_PONIES_TEST",
                "[i]Você segura as rédeas com calma e amarra os animais em silêncio.[/i]\n\nTeste " + GlyphSpirit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_DOCK_PONIES_PASS",
                "[i]Os pôneis se acalmam e até deixam uma bolsa de tabaco esquecida na sela.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_DOCK_PONIES_FAIL",
                "[i]Um pônei dá um coice no casco do barco e o barulho ecoa pela margem.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH1_BARN_WATCH_PLACE",
                "[i]Um vigia do celeiro ergue a lanterna desconfiado junto à doca de madeira.[/i]");
            Localization.ReplaceKey("CH1_BARN_WATCH_INSPECT",
                "[i]O caseiro olha para os barcos e pergunta em voz alta quem mexeu no portão do celeiro.[/i]");
            Localization.ReplaceKey("CH1_BARN_WATCH_TEST",
                "[i]Você responde com naturalidade e desvia a atenção dele para a estrada.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_BARN_WATCH_PASS",
                "[i]Convencido de que era apenas o vento, o vigia volta para dentro do celeiro.[/i]\n\nReduza a ameaça em 1. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_BARN_WATCH_FAIL",
                "[i]O vigia fica desconfiado e mantém a lanterna erguida na direção da colina.[/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH1_FLOWER_PICNIC_PLACE",
                "[i]Um hobbit recolhe cestas num campo de flores silvestres à beira do rio.[/i]");
            Localization.ReplaceKey("CH1_FLOWER_PICNIC_INSPECT",
                "[i]Sentado entre os troncos empilhados, o hobbit diz ter visto capas coloridas marchando contra a correnteza.[/i]");
            Localization.ReplaceKey("CH1_FLOWER_PICNIC_TEST",
                "[i]Você conversa com educação para arrancar detalhes do trajeto.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_FLOWER_PICNIC_PASS",
                "[i]Ele descreve com exatidão o atalho floral que leva à escadaria de Bolsão.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_FLOWER_PICNIC_FAIL",
                "[i]A conversa se prolonga enquanto mais curiosos observam do outro lado do rio.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH1_STREAM_FOOTPRINTS_PLACE",
                "[i]Pegadas pesadas de botas atravessam o campo de flores junto à margem.[/i]");
            Localization.ReplaceKey("CH1_STREAM_FOOTPRINTS_INSPECT",
                "[i]O orvalho preserva marcas largas e um lenço cinza caído perto dos troncos.[/i]");
            Localization.ReplaceKey("CH1_STREAM_FOOTPRINTS_TEST",
                "[i]Você analisa a profundidade e a direção das pegadas na relva úmida.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH1_STREAM_FOOTPRINTS_PASS",
                "[i]O rastro aponta sem dúvidas para a colina — a comitiva acabou de passar.[/i]\n\nAumente o conhecimento em 1. Ganhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_STREAM_FOOTPRINTS_FAIL",
                "[i]Você pisa num trecho lamacento e demora a reencontrar a trilha.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH1_CABIN_CHIMNEY_PLACE",
                "[i]Uma moradora acena da porta da cabana discreta entre árvores altas.[/i]");
            Localization.ReplaceKey("CH1_CABIN_CHIMNEY_INSPECT",
                "[i]Com a fumaça subindo calma da chaminé, a hobbit pergunta se vocês também vieram para o chá do velho Bilbo.[/i]");
            Localization.ReplaceKey("CH1_CABIN_CHIMNEY_TEST",
                "[i]Você responde com tato e pede informações sem confirmar o motivo da reunião.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH1_CABIN_CHIMNEY_PASS",
                "[i]Ela sorri satisfeita, mantém o segredo e aponta a saída mais discreta do bosque.[/i]\n\nAumente o conhecimento em 1. Reduza a ameaça em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_CABIN_CHIMNEY_FAIL",
                "[i]A curiosidade dela só cresce com as meias respostas.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH1_CABIN_DOG_PLACE",
                "[i]Um cão de guarda late sem parar diante da cabana entre as árvores.[/i]");
            Localization.ReplaceKey("CH1_CABIN_DOG_INSPECT",
                "[i]O latido ecoa entre os troncos espaçados e ameaça acordar toda a vizinhança.[/i]");
            Localization.ReplaceKey("CH1_CABIN_DOG_TEST",
                "[i]Você oferece um pedaço de pão e acalma o animal antes que alerte a vila.[/i]\n\nTeste " + GlyphSpirit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_CABIN_DOG_PASS",
                "[i]O cão balança o rabo em silêncio e volta para a varanda.[/i]\n\nReduza a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_CABIN_DOG_FAIL",
                "[i]O cachorro dispara um coro de latidos que desperta janelas próximas.[/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH1_CREEK_DWARF_PLACE",
                "[i]Um anão resmunga molhado junto ao córrego que corta a encosta verde.[/i]");
            Localization.ReplaceKey("CH1_CREEK_DWARF_INSPECT",
                "[i]O viajante tenta limpar as botas após escorregar no córrego e perdeu o mapa desenhado por Gandalf.[/i]");
            Localization.ReplaceKey("CH1_CREEK_DWARF_TEST",
                "[i]Você seca o mapa improvisado e orienta o anão rumo à porta verde.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH1_CREEK_DWARF_PASS",
                "[i]Aliviado, o anão agradece e compartilha um atalho útil da encosta.[/i]\n\nAumente o conhecimento em 1. Ganhe 1 inspiração. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_CREEK_DWARF_FAIL",
                "[i]Ele tropeça em um balde de água e reclama alto o bastante para ecoar na ladeira.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH1_CART_RUT_PLACE",
                "[i]Um sulco fundo de roda e caixas soltas marcam a travessia do córrego.[/i]");
            Localization.ReplaceKey("CH1_CART_RUT_INSPECT",
                "[i]Uma caixa da carroça de Gandalf ficou meio presa nas pedras da ladeira.[/i]");
            Localization.ReplaceKey("CH1_CART_RUT_TEST",
                "[i]Você força a madeira para liberar o pacote intacto.[/i]\n\nTeste " + GlyphMight + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_CART_RUT_PASS",
                "[i]Você resgata suprimentos intactos e cobre o rastro com galhos secos.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_CART_RUT_FAIL",
                "[i]A tampa cede de golpe e fere sua mão nas ferragens.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH1_LAKESIDE_FISHERMAN_PLACE",
                "[i]Um pescador hobbit observa a água calma entre as duas lagoas.[/i]");
            Localization.ReplaceKey("CH1_LAKESIDE_FISHERMAN_INSPECT",
                "[i]Encostado na encosta clara, o pescador murmura que ninguém costuma passar tão apressado ao entardecer.[/i]");
            Localization.ReplaceKey("CH1_LAKESIDE_FISHERMAN_TEST",
                "[i]Você puxa conversa sobre a pescaria e guia o papo até os visitantes.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_LAKESIDE_FISHERMAN_PASS",
                "[i]Ele indica exatamente onde a trilha dos lagos sobe para a porta redonda.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_LAKESIDE_FISHERMAN_FAIL",
                "[i]Você perde tempo ouvindo histórias de peixes gigantes enquanto o céu escurece.[/i]\n\nAumente a ameaça em 1.");

            Localization.ReplaceKey("CH1_LAKESIDE_RUMOR_PLACE",
                "[i]Um grupo de curiosos cochicha à beira dos lagos olhando para a colina.[/i]");
            Localization.ReplaceKey("CH1_LAKESIDE_RUMOR_INSPECT",
                "[i]Boatos sobre \"estranhos barbudos invadindo Bolsão\" começam a se espalhar pela margem.[/i]");
            Localization.ReplaceKey("CH1_LAKESIDE_RUMOR_TEST",
                "[i]Você desmente o rumor com segurança e envia o grupo para casa.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_LAKESIDE_RUMOR_PASS",
                "[i]Rindo da própria imaginação, os vizinhos voltam para o jantar.[/i]\n\nReduza a ameaça em 2. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_LAKESIDE_RUMOR_FAIL",
                "[i]Os cochichos viram alarma e correm depressa pela estrada.[/i]\n\nAumente a ameaça em 2.");

            // Porta Verde (gatilho hibrido imediato + atrasados)
            Localization.ReplaceKey("CH1_DOOR_PROMPT",
                "[i]Diante de você está a porta redonda e verde de Bolsão, marcada com a runa de Gandalf. Lá dentro já se ouvem risadas graves e o tilintar de canecas.[/i]\n\nEntrar move o grupo para Bolsão imediatamente. Cada herói fora deste espaço sofre 2 " + GlyphFear + " virados para baixo; negado por " + GlyphAgility + ".");
            Localization.ReplaceKey("CH1_DOOR_LATE_COUNT_PROMPT",
                "Quantos heróis não estão no espaço da Porta Verde?");
            Localization.ReplaceKey("CH1_DOOR_ENTER_ALL_TOGETHER",
                "[i]Todo o grupo se reúne diante da porta verde sem levantar suspeitas e entra junto no salão aquecido de Bolsão.[/i]\n\nAumente o conhecimento em 1.");
            Localization.ReplaceKey("CH1_DOOR_ENTER_WITH_LATE",
                "[i]A porta se abre com um estrondo. Os atrasados precisam disparar colina acima antes que os vizinhos fechem o cerco.[/i]");
            Localization.ReplaceKey("CH1_DOOR_LATE_TEST_PROMPT",
                "[b]Herói atrasado ({0}/{1})[/b]\n\nSofra 2 " + GlyphFear + " virados para baixo; negado por " + GlyphAgility + ".");
            Localization.ReplaceKey("CH1_DOOR_LATE_PASS",
                "[i]Com um salto ágil sobre a cerca, você chega à porta a tempo e ileso.[/i]");
            Localization.ReplaceKey("CH1_DOOR_LATE_PARTIAL",
                "[i]Você entra esbaforido sob os olhares chocados dos vizinhos.[/i]\n\nSofra 1 " + GlyphFear + " virado para baixo. Aumente a ameaça em 1.");
            Localization.ReplaceKey("CH1_DOOR_LATE_FAIL",
                "[i]Tropeçando em um balde, você cruza o jardim inteiro debaixo de fofocas e suspiros escandalizados.[/i]\n\nSofra 2 " + GlyphFear + " virados para baixo. Aumente a ameaça em 1.");
            Localization.ReplaceKey("CH1_INTERIOR_INTRO",
                "[i]O salão principal e a cozinha de Bolsão já estão tomados por capas molhadas, risadas e fumaça de cachimbo. Perto da janela, Gandalf murmura que deixou um baú em sua carroça na estrada do Condado.[/i]\n\nMonte os dois tabuleiros de batalha de vila lado a lado e posicione os terrenos e fichas conforme indicado.");

            // Interior de Bolsao (Ato 2 — 2 tabuleiros: Salao + Cozinha/Adega)
            Localization.ReplaceKey("CH1_DESPENSA_INSPECT",
                "[i]A despensa está um caos: Bombur ronda os queijos e Bilbo está prestes a desmaiar.[/i]");
            Localization.ReplaceKey("CH1_DESPENSA_TEST_2",
                "[i]Entre bandejas, queijos e anões famintos, você tenta pôr ordem no banquete.[/i]\n\nTeste " + GlyphWit + "; 2.");
            Localization.ReplaceKey("CH1_DESPENSA_TEST_1",
                "[i]Com os mantimentos extras do Condado, fica bem mais fácil recompor a mesa.[/i]\n\nTeste " + GlyphWit + "; 1.");
            Localization.ReplaceKey("CH1_DESPENSA_PASS",
                "[i]Queijos, presuntos e pães chegam à mesa no momento exato — até Bilbo respira aliviado.[/i]\n\nGanhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_DESPENSA_FAIL",
                "[i]Uma pilha de panelas desaba e Bombur avança sobre a torta.[/i]\n\nAumente a ameaça em 2.");
            Localization.ReplaceKey("CH1_DESPENSA_FORCE_DONE",
                "[i]Com mais improviso do que elegância, a comida finalmente chega à mesa — embora a cozinha nunca mais seja a mesma.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de busca.");

            Localization.ReplaceKey("CH1_DWALIN_INSPECT",
                "[i]Dwalin e Balin batem canecas vazias e pedem os barris da adega imediatamente.[/i]");
            Localization.ReplaceKey("CH1_DWALIN_TEST_2",
                "[i]Você ergue os barris pesados sob o olhar exigente dos dois anões.[/i]\n\nTeste " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH1_DWALIN_TEST_1",
                "[i]Com o barril resgatado lá fora na ponte, falta só um último esforço para servi-los.[/i]\n\nTeste " + GlyphMight + "; 1.");
            Localization.ReplaceKey("CH1_DWALIN_PASS",
                "[i]Você iça os barris com firmeza e conquista o respeito imediato dos dois irmãos.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_DWALIN_FAIL",
                "[i]Um barril escapa, amassando seu ombro e molhando o tapete favorito de Bilbo.[/i]\n\nSofra 1 " + GlyphDamage + " virado para baixo. Aumente a ameaça em 1.");
            Localization.ReplaceKey("CH1_DWALIN_FORCE_DONE",
                "[i]Depois de muita cerveja derramada, Dwalin e Balin dão o assunto por satisfeito — rindo alto.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH1_FILI_INSPECT",
                "[i]Fili e Kili começam a arremessar a porcelana da mãe de Bilbo pelo salão como malabaristas.[/i]");
            Localization.ReplaceKey("CH1_FILI_TEST",
                "[i]Pratos e xícaras cruzam o salão enquanto você tenta apará-los no ar.[/i]\n\nTeste " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_FILI_PASS",
                "[i]Você apara pratos e xícaras no ar com precisão, aliviando a tensão da casa.[/i]\n\nReduza a ameaça em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_FILI_FAIL",
                "[i]Uma xícara favorita se despedaça no chão sob as gargalhadas dos jovens anões.[/i]\n\nAumente a ameaça em 2.");
            Localization.ReplaceKey("CH1_FILI_FORCE_DONE",
                "[i]A última tigela pousa inteira por milagre e a cantoria muda de tom.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH1_BOFUR_INSPECT",
                "[i]Bofur e Bifur puxam uma melodia animada batendo colheres na mesa, mas a barulheira já treme os retratos na parede.[/i]");
            Localization.ReplaceKey("CH1_BOFUR_TEST",
                "[i]Você entra no ritmo para guiar a música para um tom mais baixo e calmo.[/i]\n\nTeste " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_BOFUR_PASS",
                "[i]Os anões aplaudem o compasso e abaixam o tom, devolvendo algum sossego ao salão.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_BOFUR_FAIL",
                "[i]Alguém empolga na flauta e a cantoria dobra de volume.[/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH1_BILBO_TEA_INSPECT",
                "[i]A baixela de prata favorita de Bilbo ficou esquecida sobre um banquinho instável perto da cozinha.[/i]");
            Localization.ReplaceKey("CH1_BILBO_TEA_TEST",
                "[i]Você tenta guardar cada peça no armário antes que algum cotovelo anão a derrube.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_BILBO_TEA_PASS",
                "[i]Tudo fica intacto e Bilbo suspira agradecido, apontando notas antigas no corredor.[/i]\n\nAumente o conhecimento em 1. Ganhe 1 inspiração. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_BILBO_TEA_FAIL",
                "[i]Uma tampa de bule escapa e tilinta escandalosamente no ladrilho.[/i]\n\nAumente a ameaça em 1.");

            // Encontros interiores escalonados (4-5 e 6-7 jogadores)
            Localization.ReplaceKey("CH1_OIN_GLOIN_INSPECT",
                "[i]Óin e Glóin discutem sobre a lareira do salão e já procuram lenha para um fogo ainda maior.[/i]");
            Localization.ReplaceKey("CH1_OIN_GLOIN_TEST",
                "[i]Você acomoda os dois irmãos junto à lareira e acalma a disputa sem deixar o salão pegar fogo.[/i]\n\nTeste " + GlyphWisdom + " ou " + GlyphSpirit + "; 2.");
            Localization.ReplaceKey("CH1_OIN_GLOIN_PASS",
                "[i]Satisfeitos junto às brasas, Óin e Glóin abaixam a voz e elogiam o acolhimento.[/i]\n\nAumente o conhecimento em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_OIN_GLOIN_FAIL",
                "[i]Uma faísca salta para o tapete e Bilbo solta um grito desesperado.[/i]\n\nAumente a ameaça em 1. Sofra 1 " + GlyphFear + " virado para baixo.");
            Localization.ReplaceKey("CH1_OIN_GLOIN_FORCE_DONE",
                "[i]Depois de muita fuligem e resmungos, Óin e Glóin enfim se acomodam diante do fogo.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH1_BOMBUR_FEAST_INSPECT",
                "[i]Bombur carrega três travessas de uma vez e ameaça esvaziar a despensa antes do jantar começar.[/i]");
            Localization.ReplaceKey("CH1_BOMBUR_FEAST_TEST",
                "[i]Você negocia porções e mantém a cozinha abastecida para o resto da comitiva.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH1_BOMBUR_FEAST_PASS",
                "[i]Bombur aceita esperar o prato principal e ainda libera espaço na mesa.[/i]\n\nGanhe 1 inspiração. Reduza a ameaça em 1. Descarte esta ficha de pessoa.");
            Localization.ReplaceKey("CH1_BOMBUR_FEAST_FAIL",
                "[i]Um presunto inteiro desaparece em segundos sob o olhar incrédulo de Bilbo.[/i]\n\nAumente a ameaça em 2.");
            Localization.ReplaceKey("CH1_BOMBUR_FEAST_FORCE_DONE",
                "[i]Bombur finalmente se senta satisfeito, embora quase não sobre pão para o café da manhã.[/i]\n\nAumente a ameaça em 2. Descarte esta ficha de pessoa.");

            Localization.ReplaceKey("CH1_NORI_CELLAR_INSPECT",
                "[i]Nori mexe nos frascos da despensa com um sorriso travesso que não anuncia nada bom.[/i]");
            Localization.ReplaceKey("CH1_NORI_CELLAR_TEST",
                "[i]Você intervém depressa e devolve as garrafas e talheres aos lugares certos.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_NORI_CELLAR_PASS",
                "[i]Nori dá de ombros sorrindo e promete sossegar pelo resto da noite.[/i]\n\nReduza a ameaça em 2. Ganhe 1 inspiração. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_NORI_CELLAR_FAIL",
                "[i]Uma bandeja inteira desaba na entrada da adega e ecoa pela casa.[/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH1_HALL_CHAOS_INSPECT",
                "[i]Capas, botas e instrumentos espalhados bloqueiam o corredor do salão com tantos convidados ao mesmo tempo.[/i]");
            Localization.ReplaceKey("CH1_HALL_CHAOS_TEST",
                "[i]Você organiza os pertences rapidamente para devolver passagem e ordem à entrada.[/i]\n\nTeste " + GlyphAgility + " ou " + GlyphMight + "; 2.");
            Localization.ReplaceKey("CH1_HALL_CHAOS_PASS",
                "[i]O salão respira aliviado e até Bilbo encontra um canto onde ficar de pé.[/i]\n\nReduza a ameaça em 2. Aumente o conhecimento em 1. Descarte esta ficha de ameaça.");
            Localization.ReplaceKey("CH1_HALL_CHAOS_FAIL",
                "[i]Alguém tropeça num alaúde e metade da companhia desata a rir alto.[/i]\n\nAumente a ameaça em 2.");

            Localization.ReplaceKey("CH1_GANDALF_SUPPORT",
                "[i]Gandalf pisca com calma: \"Não se perca nos detalhes. A propósito, deixei um baú na minha carroça lá na estrada do Condado... e acho que vi Lobélia rondando por lá.\"[/i]\n\nEscolha um herói para ganhar 1 inspiração.");
            Localization.ReplaceKey("CH1_GANDALF_CHOOSE_HERO",
                "Selecione o herói que ganha 1 inspiração.");

            // Carroca de Gandalf (volta opcional ao Exterior)
            Localization.ReplaceKey("CH1_WAGON_INSPECT",
                "[i]Na carroça estacionada na estrada do Condado, a caixa secreta de Gandalf e um barril de Folha de Longbottom aguardam longe dos olhares curiosos.[/i]\n\nRecompensa: título [b]Espertalhão[/b].");
            Localization.ReplaceKey("CH1_WAGON_TEST_3",
                "[i]Você se aproxima sorrateiramente da carroça para recuperar a encomenda sem alertar a vizinhança.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphAgility + "; 3.");
            Localization.ReplaceKey("CH1_WAGON_TEST_2",
                "[i]Com Lobélia longe da estrada, o caminho até a carroça está bem mais tranquilo.[/i]\n\nTeste " + GlyphWit + " ou " + GlyphAgility + "; 2.");
            Localization.ReplaceKey("CH1_WAGON_PASS",
                "[i]Você recupera a encomenda sem deixar rastro e ainda confunde quem passava pela estrada.[/i]\n\nAumente o conhecimento em 2. Descarte esta ficha de busca.");
            Localization.ReplaceKey("CH1_WAGON_FAIL",
                "[i]Um rangido da roda denuncia sua presença e um vizinho grita da janela.[/i]\n\nAumente a ameaça em 2. Sofra 1 " + GlyphFear + " virado para baixo.");
            Localization.ReplaceKey("CH1_WAGON_NO_TITLE_FALLBACK",
                "[i]O título correspondente não está disponível na coleção ativa.[/i]\n\nAumente o conhecimento em 1.");

            // Terrenos do Interior (no padrao oficial TERRAIN_NODE_*)
            Localization.ReplaceKey("CH1_TERRAIN_TABLE",
                "[b]Mesa[/b]\n\n[i]Uma mesa farta ocupa o centro do salão de Bolsão.[/i]\n\nVocê pode interagir com a mesa e testar " + GlyphSpirit + "; 1. Se passar, ganhe 1 inspiração e fique encorajado.");
            Localization.ReplaceKey("CH1_TERRAIN_BARREL",
                "[b]Barris[/b]\n\n[i]Barris de cerveja estão empilhados junto à parede da adega.[/i]\n\nVocê pode interagir com os barris e testar " + GlyphWisdom + "; 2.");
            Localization.ReplaceKey("CH1_TERRAIN_FIRE",
                "[b]Lareira[/b]\n\n[i]As chamas aquecem o salão e iluminam o mapa antigo sobre a mesa.[/i]");

            // Ato 3 — Thorin, Cancao e Contrato
            Localization.ReplaceKey("CH1_THORIN_ARRIVAL",
                "[i]Uma batida pesada sacode a porta verde. Quando ela se abre, entra Thorin Escudo de Carvalho — e todo o salão silencia.[/i]");
            Localization.ReplaceKey("CH1_THORIN_INTRO",
                "[i]Thorin examina o salão e desenrola o mapa da Montanha Solitária. Gandalf pousa sobre a mesa a chave secreta de Erebor.[/i]");
            Localization.ReplaceKey("CH1_THORIN_SONG",
                "[i]Os anões entoam a Canção da Montanha Solitária:\n\n\"Além das montanhas sombrias e frias\nA masmorras profundas e cavernas antigas\nDevemos partir antes do romper do dia\nPara resgatar nosso ouro esquecido...\"[/i]\n\nCada herói pode testar " + GlyphSpirit + ". Informe o total de " + GlyphSuccess + " do grupo.");
            Localization.ReplaceKey("CH1_THORIN_SONG_PASS",
                "[i]A melodia ressoa fundo no coração da comitiva, dissipando o medo da estrada que aguarda.[/i]\n\nReduza a ameaça em 2.");
            Localization.ReplaceKey("CH1_THORIN_SONG_FAIL",
                "[i]O peso do dragão Smaug paira no silêncio que segue a canção, mas ninguém recua.[/i]");
            Localization.ReplaceKey("CH1_CONTRACT_PROMPT",
                "[i]Balin estende o contrato de saqueador: \"Sua parte é um décimo quarto do tesouro... se sobreviver. O que decidem?\"[/i]");
            Localization.ReplaceKey("CH1_CONTRACT_ACCEPT",
                "[i]O contrato é assinado sob o olhar satisfeito de Gandalf e um aceno respeitoso de Thorin. A Companhia parte bem preparada ao amanhecer.[/i]\n\nAumente o conhecimento em 2. A Companhia recebe bônus de preparação no Capítulo 2.");
            Localization.ReplaceKey("CH1_CONTRACT_DECLINE",
                "[i]O peso da aventura fala mais alto e Bilbo desaba desmaiado no tapete. Na manhã seguinte, a casa está silenciosa e vazia — restando apenas o contrato sobre a mesa e uma corrida colina abaixo.[/i]");
            Localization.ReplaceKey("CH1_ENDING_MORNING_AFTER_THREAT",
                "[i]A confusão em Bolsão atingiu o limite. Exausto, Bilbo apaga no sofá e acorda sozinho com o sol alto. A Companhia já partiu — resta correr pela estrada do Condado com o contrato na mão.[/i]");

            // Eventos de rodada (ROUND_START)
            Localization.ReplaceKey("CH1_ROUND_EXT_GOSSIP",
                "[i]As luzes se acendem nas janelas do Condado. Melhor encontrar Bolsão antes que a vizinhança faça perguntas demais.[/i]");
            Localization.ReplaceKey("CH1_ROUND_EXT_DUSK",
                "[i]A névoa noturna se adensa nas colinas. Passos apressados e vozes graves ecoam ao longe na direção de Bolsão.[/i]");
            Localization.ReplaceKey("CH1_ROUND_EXT_DWARVES",
                "[i]Mais anões encapuzados passam pela estrada carregando instrumentos e capas ensopadas — a reunião já começou.[/i]");
            Localization.ReplaceKey("CH1_ROUND_INT_BOMBUR",
                "[i]A festa ferve. Bombur pergunta alto se já é hora da segunda ceia.[/i]");
            Localization.ReplaceKey("CH1_ROUND_INT_PLATES",
                "[i]Risos e tinidos de louça fazem as paredes de Bolsão vibrarem.[/i]");
            Localization.ReplaceKey("CH1_ROUND_INT_WAGON",
                "[i]Gandalf olha pela janela redonda: \"Lembrem-se da carroça lá fora... antes que seja tarde.\"[/i]");
        }
    }
}
