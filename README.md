# Coop Launcher

Launcher de coop local para Windows, com BattleBlock Theater, Hollow Knight Family Coop e Rhythm Doctor.

## Versão 0.7.4

- Pulso em Equipe 0.6.0: menus e cutscenes usam as entradas normais do jogo; botões dos controles configurados também confirmam e seguram o skip. Os números dos jogadores aparecem junto aos corações, e o aviso só aparece quando alguém erra.
- Quando duas linhas do mesmo coração estão ativas, os dois jogadores desse coração recebem linhas separadas. Em músicas de um coração, o pulso coletivo continua exigindo todos os jogadores.
- O menu F6 tem menos textos, mostra os controles atribuídos sem o falso aviso de desconexão e oferece Edega e Cole (DJ).

- Em Rhythm Doctor, **Adicionar e instalar mod** permite escolher `Rhythm Doctor.exe` e instala o Pulso em Equipe na mesma ação. O mod está incluído no executável do Coop Launcher.
- Quem já tem o app pode usar **Atualizações** para receber a nova versão. Se o jogo estiver em outra pasta, use **Adicionar e instalar mod** e selecione o executável do jogo.

- Corrige a atualização de Rhythm Doctor em novas instalações: o cartão fica visível, o jogo é localizado nas bibliotecas da Steam e em pastas comuns, e o pacote incluído é instalado ao abrir o launcher atualizado quando o jogo está presente.
- O botão geral de atualização também instala o mod ausente. Se o jogo estiver em uma pasta diferente, use **Localizar jogo** no cartão de Rhythm Doctor.

- Rhythm Doctor: o app inclui o mod Pulso em Equipe 0.6.0 e permite instalar, atualizar, jogar com mod ou abrir o jogo original.
- O cartão do jogo mostra a arte oficial. Durante as músicas, um aviso discreto identifica quem acertou ou errou; o menu F6 bloqueia as ações do jogo enquanto os controles são configurados.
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

O mod de Rhythm Doctor também pode ser [baixado separadamente com instalador](https://nick-chagas.github.io/coop-launcher/downloads/Pulso-em-Equipe-Rhythm-Doctor-0.6.0.zip). Extraia o ZIP, feche o jogo e execute `Instalar.bat`; o instalador pede `Rhythm Doctor.exe` quando necessário. SHA-256: `753F7ECE9BEEA4A15E8B20AAA3A863A77C552A649E412C4D1C2D305448702550`.

## Publicar atualizações

O launcher lê `updates-v3.json` do site. Ao publicar uma nova versão do aplicativo ou do mod, adicione o arquivo com um nome novo em `downloads/`, calcule o SHA-256, atualize a versão, a URL e o hash no manifesto, e publique o commit. O manifesto legado `updates.json` continua sem oferecer patch do Family Coop ao launcher 0.5.0.

O pacote `BattleBlock-mod-*.xml` descreve patches por hash do executável original. Builds não reconhecidos não são modificados. O código fonte do launcher está em `src/`.

Arte promocional de Hollow Knight: [Team Cherry](https://www.hollowknight.com/). A capa de BattleBlock Theater vem da biblioteca Steam. Projeto independente dos criadores dos jogos.

Arte promocional de Rhythm Doctor: [7th Beat Games na Steam](https://store.steampowered.com/app/774181/Rhythm_Doctor/).

O Family Coop é uma adaptação do [HollowKnight-Local8](https://github.com/RaulSB-code/HollowKnight-Local8). O arquivo completo requer uma instalação existente com o Modding API; o launcher guarda a DLL anterior com sufixo `.previous`.
