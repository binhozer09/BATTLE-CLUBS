# ILHA FINAL — Battle Royale 3D Mobile (Unity)

Jogo original de battle royale em terceira pessoa, feito para substituir o
conteúdo antigo deste repositório **sem mexer no que já está configurado**:
o workflow `.github/workflows/android-apk.yml` e a licença Unity Personal nos
segredos do repositório continuam exatamente como estavam. O script
`Unity/Assets/Editor/BattleClubsProjectSetup.cs` mantém o mesmo contrato
(`GenerateForCI()` é o `buildMethod` do workflow) e ganhou uma etapa nova:
baixar as texturas reais durante o build.

O cenário é uma **ilha tropical original** (praia, grama, muitos coqueiros e
árvores, casas de vila com telha/varanda, galpão de metal enferrujado, pedras
com musgo e estradas de asfalto ligando as casas e o galpão). A jogabilidade e
o HUD seguem o estilo clássico de battle royale mobile, com identidade,
nome, mapa, personagens e assets próprios. As superfícies usam **texturas
PBR reais CC0 do Poly Haven** (grama, areia, concreto rachado, madeira, metal
corrugado enferrujado, tijolo, reboco, telha de barro, pedra com musgo e
tecido), com mapas de cor, relevo (normal) e oclusão (AO).

## Como funciona

- `Unity/Assets/Editor/BattleClubsProjectSetup.cs` prepara o projeto:
  1. Baixa as 40 texturas CC0 (1K JPG) que faltam do CDN público do
     Poly Haven para `Unity/Assets/Resources/Textures/` — o repositório só
     carrega arquivos de texto, então as imagens chegam durante o build no
     GitHub Actions (ou ao abrir o projeto/menu **Battle Clubs → Generate
     Mobile Scene** no Editor). Só baixa o que falta.
  2. Configura a importação: `_nor` como Normal Map, `_rough`/`_ao` lineares,
     `_diff` em sRGB, wrap Repeat e compressão padrão mobile (Android ≤1024).
  3. Cria a cena `Assets/Scenes/BattleClubs.unity` com o componente
     `BattleClubsGame` e registra em Build Settings.
- `Unity/Assets/Scripts/BattleClubsGame.cs` constrói o jogo inteiro em tempo
  de execução: terreno da ilha com relevo, personagens humanoides
  arredondados com animação procedural de corrida, loot, 19 bots, zona segura
  em fases, minimapa circular, drop de paraquedas e HUD mobile completo.
  Cada material prefere a textura real via `Resources.Load`; **se o download
  falhar ou a textura não existir, usa a textura procedural equivalente**
  gerada no código — o build nunca quebra por causa de textura. Os mapas
  `_rough` são baixados e importados, mas o shader Standard não tem slot de
  roughness: o brilho usa um valor escalar por material.
- Fontes e licenças das texturas: `TEXTURES_SOURCES.md` (todas CC0 1.0,
  uso comercial liberado, sem atribuição obrigatória).
- Não é preciso nenhum prefab ou modelo no projeto.

## Jogabilidade

- 20 jogadores (você + 19 bots), último sobrevivente vence.
- Loot no chão com coleta ao passar por cima: pistola, submetralhadora,
  rifle, escopeta, munição, kit médico e colete.
- **2 slots de arma** com troca rápida tocando nos slots (teclas `1`/`2`/`Tab`).
- Mira assistida no botão de atirar, recarga, correr, pular, **agachar**,
  curar com kit, **parede de cobertura colocável** e painel de **mochila**.
- Zona segura que encolhe em fases, com aviso, parede translúcida e dano
  fora dela. Bots lutam entre si e fogem da zona.
- Drop de paraquedas com rifle, kit e colete durante a partida.
- Telas inicial, de vitória e de derrota com posição e eliminações.

## Controles (celular)

- Joystick flutuante inferior esquerdo: andar
- Arrastar no lado direito da tela: girar câmera/mira
- Botão vermelho **ATIRAR**: atirar com mira assistida
- **PULAR**, **CORRER**, **AGACHAR**, **RECARREGAR**, **CURAR**
- **PAREDE**: coloca uma parede de cobertura à frente
- **MOCHILA**: abre o painel com armas, munição, kits, colete e paredes
- Slots de arma no topo direito: tocar troca de arma

No Editor (teclado/mouse): `WASD` anda, mouse com botão direito gira a
câmera, clique/`F` atira, `Shift` corre, `Espaço` pula, `C` agacha,
`R` recarrega, `H` cura, `G` coloca parede, `B` mochila, `1`/`2` troca arma.

## Gerar o APK

Igual ao processo já configurado neste repositório:

1. Envie o código para a branch `main` (mudanças em `Unity/**` disparam o
   build) ou rode manualmente em **Actions → Build Android APK → Run workflow**.
2. O GitHub Actions usa a licença Unity Personal dos segredos do repositório
   (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) — nenhum valor fica no
   código. Durante o build, o `GenerateForCI()` baixa as texturas CC0 do
   Poly Haven (precisa de internet no runner, que o GitHub Actions tem); se
   alguma falhar, o APK sai mesmo assim com as texturas procedurais.
3. Ao terminar, baixe o artefato **Battle-Clubs-Android-APK** na página da
   execução; dentro do zip está o APK para instalar no celular.

Requisitos: Unity **2022.3.62f1** (versão registrada em
`Unity/ProjectSettings/ProjectVersion.txt`). O projeto usa apenas módulos
básicos (`ai`, `physics`, `ui`, `unitywebrequest` no `Packages/manifest.json`);
não depende de Animator, áudio, partículas ou Terrain do Unity.
