# Coop Launcher

Launcher de coop para Windows, com BattleBlock Theater, Hollow Knight Family Coop, Rhythm Doctor, Stardew Valley e Nine Sols.

## Versão 0.9.6

- A instalação de Nine Sols grava no `doorstop_config.ini` o caminho absoluto da biblioteca Mono referente ao executável escolhido. O launcher verifica essa configuração antes de considerar os arquivos instalados.
- Teste local: sem o caminho da biblioteca, a DLL aparecia carregada no processo, mas o BepInEx não criava log. Com o caminho absoluto, o BepInEx e o plugin 0.1.4 carregaram com `winhttp.dll` e com `version.dll` em testes separados. Isso ainda não comprova o resultado da instalação do outro PC.

## Versão 0.9.5

- No Nine Sols do Game Pass, o executável escolhido em `XboxGames` aparece em execução sob `WindowsApps`. O launcher agora reconhece que são a mesma instalação e não pede para trocar para a pasta protegida.
- O carregamento do plugin no menu de título é separado da inicialização do cooperativo dentro da partida. O aviso após 30 segundos aceita o plugin carregado no log, sem exigir que uma partida já tenha sido aberta.
- Teste local: pacote 0.1.4 instalado neste PC; iniciado pelo mesmo método do launcher; `BepInEx/LogOutput.log` registrou `Loading [Nine Sols Local Coop Prototype 0.1.4]`; os dois caminhos de processo foram reconhecidos como a mesma instalação. O problema da instalação separada do irmão ainda depende de evidência daquela máquina.

## Versão 0.9.4

- Diagnóstico de Nine Sols registra a arquitetura do executável, a versão de UnityPlayer, as primeiras linhas e mensagens de erro de `output_log.txt`, além das DLLs carregadas enquanto o jogo está aberto. O launcher guarda essa captura para o botão Copiar diagnóstico, mesmo se o jogo já tiver fechado.
- O app diferencia arquivos instalados de mod efetivamente carregado. Esta versão é diagnóstica: não altera o pacote 0.1.4 nem afirma que o carregador alternativo resolveu o PC de outra pessoa.

## Versão 0.9.3 / Vale em Equipe 0.3.1

- O relógio do Stardew é pausado de verdade enquanto um jogador está em uma cutscene, comendo ou atravessando uma transição. Compras e inventário continuam no ritmo normal; a pausa padrão do jogo quando todos pausam permanece ativa.
- A ferramenta automática passa a usar o alvo real da ferramenta no controle. A carona impede o passageiro de correr no lugar enquanto acompanha o cavalo.
- O UI Info Suite 2 já inicia com a exibição de alcance ativada para o controle. A página de opções reduz suas dimensões para a área disponível em tela dividida.
- Compilado e iniciado com Stardew Valley 1.6.15 e SMAPI 4.5.2 neste PC. Movimento com três jogadores, cavalo e cutscenes ainda precisam de uma partida cooperativa para validação visual.

## Versão 0.9.2

- Em Nine Sols, Atualizar mod tenta o carregador alternativo `version.dll` quando uma instalação anterior não criou `BepInEx/LogOutput.log`. O `winhttp.dll` anterior é preservado com sufixo `.cooplauncher.disabled`.
- Se já existir um `version.dll` diferente, o app não o substitui e pede o diagnóstico. O diagnóstico agora informa o estado dos dois proxies e as últimas linhas de `output_log.txt`.
- O reparo foi testado com o BepInEx local e em instalações simuladas. A instalação do outro PC ainda precisa abrir o jogo para confirmar o carregamento.

## Versão 0.9.1

- Nine Sols inclui o mod 0.1.4 e BepInEx no download e no app. F9 ou LB+RB+Y abre a seleção de controles; o botão de mapa do controle 2 abre os jades dele. Os botões permanentes F8/F10 foram retirados.
- A ressurreição consome um cachimbo do sobrevivente. A entrada do jogador 2 é suspensa durante cenas do jogador 1; perto de portas do tipo `LockedDoor`, o segundo jogador é reunido ao lado do primeiro. O foco máximo e as habilidades da campanha seguem os desbloqueios do jogador 1, enquanto jades equipados são separados.
- O HUD do jogador 2 segue a visibilidade do HUD original. O tutorial inicial oculta a barra de vida do próprio jogo; a aparência completa após essa etapa, portas e ressurreição ainda precisam de teste cooperativo. Por isso o mod continua marcado como prévia.

## Versão 0.9.0

- Jogar sem mod agora permite localizar o executável nos cinco jogos. Rhythm Doctor desativa o carregador de mods nessa abertura; BattleBlock restaura o executável original antes de iniciar; Hollow Knight valida os backups necessários.
- Atualizar mod em cada página baixa o pacote publicado, verifica o SHA-256 e aplica ou repara os arquivos. A aba Atualizações informa versões disponíveis sem bloquear os botões dos jogos.
- Biblioteca e páginas reorganizadas, com capa vertical e banner oficiais de Nine Sols. Testes em instalações simuladas cobriram os cinco downloads e a abertura dos executáveis originais; cada instalação real ainda precisa ser conferida no próprio PC.

## Versão 0.8.9

- Nine Sols confirma o carregamento do mod no log da sessão atual. A atualização informa que copiou arquivos e pede para abrir o jogo para validar.
- Se o executável aberto estiver em outra pasta, o launcher corrige o caminho salvo e orienta atualizar o mod nessa instalação. O botão Copiar diagnóstico reúne caminho, arquivos do carregador e mensagens relevantes do BepInEx para identificar falhas de inicialização.

## Versão 0.8.8

- Nine Sols preserva o caminho escolhido mesmo quando a pasta deixa de passar na validação; a página agora mostra o caminho e o arquivo ausente. A navegação não troca mais o executável salvo por uma detecção automática.
- O botão Atualizar mod baixa o pacote do manifesto público, verifica os hashes e instala BepInEx e o plugin na instalação escolhida. Teste em uma pasta simulada confirmou o carregador, o núcleo e o plugin.

## Versão 0.8.7

- Nine Sols instala BepInEx e o plugin automaticamente ao selecionar o executável. Reinstalar mod repõe o pacote incluído no app, preservando arquivos anteriores com sufixo `.cooplauncher.previous`.
- O cartão informa se o jogo carregou o mod. Após iniciar em dupla, o launcher confere o log e mostra os caminhos do executável escolhido e do processo aberto caso o mod não carregue.

## Versão 0.8.6

- Nine Sols entrou na biblioteca com detecção do Game Pass PC, escolha manual de `NineSols.exe`, instalação do mod incluído, jogo original sem mod e atualização do pacote pelo servidor. O mod 0.1.3 é uma **prévia** para dois controles no mesmo PC.
- O jogador 2 tem roupa vermelha, vida e foco próprios, escolha de controle e jades equipados separadamente. Desbloqueios e upgrades da campanha são compartilhados. F8 ou LB+RB+Y abre a escolha do controle principal; o segundo entra com A. F10 ou LB+RB+X no controle 2 abre os jades. Uma carga de ressurreição volta em checkpoints.
- Os testes automáticos confirmaram dois controles independentes, HUD duplicado, menu bloqueando entradas do jogo, jade isolado, carregamento de build salva, sincronização do valor base de upgrades e ressurreição. Inimigos, câmera, cutscenes, transições e campanha longa ainda precisam de validação com jogadores; por isso a etiqueta prévia permanece.
- O pacote inclui BepInEx 5.4.23.6 e o aviso de licença correspondente. A arte de Nine Sols usada no cartão veio do projeto NineSols-Multiplayer, sob licença MIT (`src/NineSols-art-LICENSE.md`).

## Versão 0.8.5

- **Versão 0.8.5:** cada jogo oferece Baixar mod para salvar o arquivo embutido, verificado por SHA-256, sem modificar o jogo. As capas usam a proporção original 2:3 e as páginas usam banners oficiais largos.

## Versão 0.8.4

- **Versão 0.8.4:** os quatro jogos aparecem na Biblioteca mesmo antes da instalação. A página de cada jogo tem banner e ações de mod; Explorar adiciona à Biblioteca e tenta localizar o executável para instalar o mod. Stardew busca Game Pass PC e Steam em unidades locais, com seleção manual quando necessário.

## Versão 0.8.3

- **Versão 0.8.3:** capas da Biblioteca agora abrem a página de cada jogo, com arte, estado e todos os botões; Voltar retorna à grade.

## Versão 0.8.2

- **Versão 0.8.2:** Explorar ganhou destaque ilustrado de Stardew Valley e a Biblioteca mostra capas em grade, com os mesmos controles de cada jogo abaixo.

## Versão 0.8.1

- **Versão 0.8.1:** Vale em Equipe 0.3.0 adiciona **Reiniciar dia** na aba Sair para o anfitrião, com confirmação e recarga do último save; os convidados entram novamente. A pausa agora congela apenas o relógio: inventário requer que todos abram o menu, enquanto comida, transições, ônibus, elevador, escadas e cutscenes param o tempo quando qualquer jogador está nessas ações. O UI Info Suite 2 aceita clique do analógico direito para ver um alcance e gatilho esquerdo + clique do analógico direito para ver todos.
- O Pause in Multiplayer Revived da versão anterior é desativado, com a pasta preservada em `Mods/.PauseInMultiplayer-disabled-by-Vale`.
- **Vale em Equipe 0.2.0** para Stardew Valley no Game Pass PC ou Steam: carona no cavalo, permissões de construção na Robin para fazendeiros convidados e seleção automática de machado ou picareta ao usar a ferramenta em árvores, galhos, pedras e recursos grandes.
- O cartão de Stardew instala nosso mod incluído no app, além de SMAPI 4.5.2 e UI Info Suite 2 2.3.7 baixados dos lançamentos oficiais com SHA-256 verificado. Cada jogador instala o pacote no próprio PC.
- No botão **Atualizar pacote**, o launcher usa o manifesto publicado para baixar versões novas do nosso mod. **Jogar com Vale em Equipe** abre o SMAPI; **Jogar sem mod** abre o executável original.
- A pausa compartilhada congela o relógio durante eventos e ações que pausam no modo solo. A exibição da mesma cutscene para todos ainda não está implementada.

## Versão 0.7.6

- Pulso em Equipe 0.6.2: fotos sem nomes no menu F6; faixa discreta indica pelos números os jogadores de cada coração e destaca quem precisa apertar. A indicação própria de erro foi removida. O botão A confirma a tela de game over.
- Quando duas linhas do mesmo coração estão ativas, os dois jogadores desse coração recebem linhas separadas. Em músicas de um coração, o pulso coletivo continua exigindo todos os jogadores.
- O menu F6 tem menos textos, mostra os controles atribuídos sem o falso aviso de desconexão e oferece Edega e Cole (DJ).

- Em Rhythm Doctor, **Adicionar e instalar mod** permite escolher `Rhythm Doctor.exe` e instala o Pulso em Equipe na mesma ação. O mod está incluído no executável do Coop Launcher.
- Quem já tem o app pode usar **Atualizações** para receber a nova versão. Se o jogo estiver em outra pasta, use **Adicionar e instalar mod** e selecione o executável do jogo.

- Corrige a atualização de Rhythm Doctor em novas instalações: o cartão fica visível, o jogo é localizado nas bibliotecas da Steam e em pastas comuns, e o pacote incluído é instalado ao abrir o launcher atualizado quando o jogo está presente.
- O botão geral de atualização também instala o mod ausente. Se o jogo estiver em uma pasta diferente, use **Localizar jogo** no cartão de Rhythm Doctor.

- Rhythm Doctor: o app inclui o mod Pulso em Equipe 0.6.2 e permite instalar, atualizar, jogar com mod ou abrir o jogo original.
- O cartão do jogo mostra a arte oficial. Durante as músicas, a faixa do mod indica pelos números quem controla cada coração; o menu F6 bloqueia as ações do jogo enquanto os controles são configurados.
- No jogo, F6 abre as configurações de 1 a 4 jogadores, controles, personagens e escolha entre o coração de cima e o de baixo. Com 3 jogadores a divisão é 2+1; com 4, 2+2. Os jogadores no mesmo coração precisam acertar o pulso juntos.
- Os retratos são carregados dos arquivos do jogo instalado, sem redistribuir as imagens do jogo neste repositório.

- O executável inclui o pacote do mod BattleBlock 1.3.0, a DLL Family Coop 0.2.1 e o pacote Rhythm Doctor. A primeira instalação desses mods funciona sem baixar o arquivo do mod.
- O botão Atualizar continua buscando versões futuras no servidor.
- Detecta o mod BattleBlock instalado mesmo quando o backup antigo não está na pasta; só recupera arquivos quando os hashes originais conferem.
- O botão de atualização do BattleBlock baixa o pacote mesmo quando a versão do pacote já está em cache.
- Detecta o mod Hollow Knight na pasta ativa ou no perfil Family Coop e oferece o arquivo completo verificado por SHA-256.
- Reconhece os builds 23591838 e 25916588 do BattleBlock Theater.
- Corrige a abertura do executável selecionado, inclusive quando o jogo está em outra pasta.
- Atualiza o mod do BattleBlock por um botão próprio. O pacote de patch é verificado por SHA-256 e o executável original é preservado.
- Mantém as atualizações do aplicativo e do Hollow Knight Family Coop.

[Baixar o Coop Launcher](https://nick-chagas.github.io/coop-launcher/). Cada pessoa precisa ter o próprio jogo instalado. Este repositório não distribui o executável do jogo.

O mod de Rhythm Doctor também pode ser [baixado separadamente com instalador](https://nick-chagas.github.io/coop-launcher/downloads/Pulso-em-Equipe-Rhythm-Doctor-0.6.2.zip). Extraia o ZIP, feche o jogo e execute `Instalar.bat`; o instalador pede `Rhythm Doctor.exe` quando necessário. SHA-256: `21D08E3B82444E18A035BE1790378E2A159E2848B5DE79D4BB15D6A5DE5968D7`.

## Publicar atualizações

O launcher lê `updates-v3.json` do site. Ao publicar uma nova versão do aplicativo ou do mod, adicione o arquivo com um nome novo em `downloads/`, calcule o SHA-256, atualize a versão, a URL e o hash no manifesto, e publique o commit. O manifesto legado `updates.json` continua sem oferecer patch do Family Coop ao launcher 0.5.0.

O pacote `BattleBlock-mod-*.xml` descreve patches por hash do executável original. Builds não reconhecidos não são modificados. O código fonte do launcher está em `src/`.

Arte promocional de Hollow Knight: [Team Cherry](https://www.hollowknight.com/). A capa de BattleBlock Theater vem da biblioteca Steam. Projeto independente dos criadores dos jogos.

Arte promocional de Rhythm Doctor: [7th Beat Games na Steam](https://store.steampowered.com/app/774181/Rhythm_Doctor/).

O Family Coop é uma adaptação do [HollowKnight-Local8](https://github.com/RaulSB-code/HollowKnight-Local8). O arquivo completo requer uma instalação existente com o Modding API; o launcher guarda a DLL anterior com sufixo `.previous`.
