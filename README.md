# Tavinho SummerCart64Menu

Firmware personalizada para Nintendo 64 baseada no projeto **N64FlashcartMenu**, com foco no **SummerCart64** e melhorias voltadas para capas, vídeos, áudio, descanso de tela, idiomas e ferramentas de conversão para usuários finais.

Firmware by: **Tavinho.games**

Siga no Instagram: **[@tavinho.games](https://instagram.com/tavinho.games)**  
Inscreva-se no canal: **[youtube.com/@tavinho-games](https://youtube.com/@tavinho-games)**

---

## Conheça o projeto em vídeo

<a href="https://www.youtube.com/watch?v=KXETAlhkv7w&t=26s">
  <img src="assets/video-preview.png" alt="Assista ao vídeo: SummerCart64 com vídeos, capas e menu personalizado" width="600">
</a>

---

## Sobre o projeto

Este projeto é uma versão personalizada do firmware para o EverDrive SummerCart64, que inclui diversos novos recursos, entre eles:

- Pré-visualização de vídeos ou imagens em miniatura durante a seleção dos jogos;
- Vídeos em 320x240 ao selecionar um jogo;
- Fallback(Alternância) automática opcional entre imagem e vídeo;
- Áudio da Pré-visualização ligado/desligado;
- Descanso de tela com imagens no cartão SD;
- Idioma do menu em Português, Inglês e Espanhol;
- Ferramenta Windows para converter vídeos, áudios e imagens.

---

## Arquivo da firmware

O arquivo principal da firmware é:

```text
sc64menu.n64
```

Para usar no SummerCart64, copie o arquivo para a raiz do seu cartão SD(substituindo o seu atual).

> Recomenda-se sempre realizar um backup do seu "sc64menu.n64". antes de realizar a substituição.

---

### Previews dos jogos

Os arquivos referente as capas exibidas na listagem de jogos são:

- `boxart_front.png`
- `boxart_front_small.bmv` — cópia 160x120 do vídeo, usada na lista para o vídeo não travar (sem ela, a lista usa o `boxart_front.bmv`)
- `boxart_front.bmv`

--- 

### Vídeo dos jogos

O arquivo referente ao vídeo exibido ao selecionar um jogo é:

- `boxart_front.bmv`

---

### Áudio dos vídeos

O arquivo referente ao áudio do vídeo de um jogo é:

- `boxart_front.wav64`

Esse áudio pode tocar junto da preview de vídeo quando a opção estiver ativada no menu.

---

### Caminho dos arquivos metadata

A firmware busca os arquivos de midia na pasta metadata de cada ROM

Exemplo de estrutura de metadata:

```text
F:\menu\metadata\N\G\E\E\boxart_front.png
F:\menu\metadata\N\G\E\E\boxart_front.bmv
F:\menu\metadata\N\G\E\E\boxart_front.wav64
```

O caminho "`N\G\E\E`" é definido com base no código interno de cada ROM. Para localizar o diretório correspondente à ROM desejada, utilize a ferramenta MultiToolsSummerCart64, disponível neste GitHub.

---

### Metadados prontos (PT-BR, EN, ES)

As pastas `metadatas-PT-BR`, `metadatas-EN` e `metadatas-ES` trazem o `metadata.ini` e o `description.txt` de 391 jogos de Nintendo 64, em 810 versões de ROM (americanas, europeias, japonesas e outras), cada pasta num idioma:

- **nome** da versão, **autor** (desenvolvedora | editora), **data de lançamento** daquela versão e **classificação etária** (vinda da ESRB);
- **site** da editora, quando ela ainda existe (ex.: `https://www.ea.com` no *007: The World Is Not Enough*). Jogos de editoras que fecharam, como Midway, Acclaim ou Titus, ficam sem site;
- **descrição curta** de até 120 caracteres, que aparece na tela do jogo no menu;
- `description.txt` com a descrição e uma ficha com gênero, empresas, lançamento, ESRB e código da ROM.

Para usar, copie o conteúdo da pasta do idioma desejado para `menu\metadata` no cartão SD (ex.: `metadatas-PT-BR\N\K\T\E\metadata.ini` → `F:\menu\metadata\N\K\T\E\metadata.ini`). Arquivos `metadata.ini`/`description.txt` que já existirem no cartão serão substituídos; capas e vídeos não são afetados.

Ou deixe a ferramenta fazer isso: na página **Metadados**, o botão **Buscar online** baixa os metadados do jogo selecionado (da pasta [`metadatas`](https://github.com/Guga-Tavinho/Tavinho-SummerCart64Menu/tree/main/metadatas) deste repositório, pelo código da ROM, no idioma da ferramenta) e preenche os campos; e, para vários jogos de uma vez, marque os jogos na lista (ou **Todos**) e clique em **Buscar metadados online**, que grava direto no cartão.

Quando o dia ou o mês de lançamento não são conhecidos, a data fica como `AAAA-MM` ou `AAAA`. Códigos, datas, empresas e ESRB vêm do [libretro-database](https://github.com/libretro/libretro-database) e do [n64-flashcart-menu-metadata](https://github.com/n64-tools/n64-flashcart-menu-metadata), conferidos entre si; as descrições foram escritas para este projeto.

---

### Descanso de tela

A firmware possui descanso de tela configurável.

Opções disponíveis no menu:

```text
Desligado
60 segundos
90 segundos
120 segundos
```

As imagens do descanso de tela ficam em:

```text
\menu\images
```

O formato para o descanso de tela é:

```text
.scimg
```

Esse formato já é pré-tratado para o Nintendo 64, evitando a necessidade de decodificar PNG durante a execução, utilize a ferramenta "MultiToolsSummerCart64" para converter suas imagens.
> Recomendado imagens no tamanho "640x480".

Exemplo do caminho:

```text
F:\menu\images\imagem1.scimg
F:\menu\images\imagem2.scimg
F:\menu\images\imagem3.scimg
```

As imagens são exibidas em sequência.

---

### Idiomas

Esta versão possui opção de idioma para alterar os textos da firmware.

Idiomas disponíveis:

- Português;
- Inglês;
- Espanhol.

Basta delecionar o idioma desejado no menu.

---

## Multi Tools SummerCart64

O projeto inclui uma ferramenta para Windows chamada:

```text
MultiToolsSummerCart64.exe
```

Esta ferramenta reúne todos os recursos necessários para utilizar o firmware, incluindo conversores de vídeo, imagem e áudio, busca de metadatas, organização de ROMs e outras funcionalidades.

---

### Versão com interface gráfica

Também existe uma versão com janelas, botões e seletores de arquivo:

```text
MultiToolsSummerCart64Gui.exe
```

Ela trabalha direto no cartão SD, que é detectado sozinho:

- **Meus jogos:** lista todas as ROMs do cartão, com miniatura e o que cada uma já tem (capa, vídeo, áudio). Ao escolher um jogo, o vídeo `.bmv` toca na prévia do jeito que aparece no N64, com o som do `.wav64`. Os botões **<** e **>** ao lado da prévia alternam entre o vídeo, a capa (`boxart_front.png`) e as outras imagens da pasta do jogo, quando houver (`boxart_back.png`, `boxart_top.png`, `gamepak_front.png`...). Imagens que o jogo ainda não tem aparecem como "Sem imagem": clique na prévia para escolher um arquivo, que é ajustado para o tamanho do menu (até 158x158) e gravado com o nome certo. **Remover** apaga do cartão o que está na prévia: o vídeo (com o áudio) ou a imagem;
- **Buscar vídeo local / imagens:** escolha (ou arraste até o jogo) um `.mp4` ou uma imagem; para a capa e as outras imagens, clique na imagem (ou no espaço vazio) da prévia. A conversão é feita e o resultado é gravado direto na pasta `menu\metadata` certa da ROM;
- **Jogos marcados:** cada jogo da lista tem uma caixa de marcar, e **Todos** marca (ou desmarca) de uma vez todos os jogos que aparecem na lista (respeitando a busca e o filtro);
- **Buscar vídeo online / Buscar vídeos online:** busca os vídeos da pasta [`videos`](https://github.com/Guga-Tavinho/Tavinho-SummerCart64Menu/tree/main/videos) deste repositório, sugere o vídeo de cada jogo pelo nome (também pelo título gravado na ROM, o que acha traduções como `MK 64 (BR)`), baixa, converte e grava no cartão — para um jogo (**Buscar vídeo online**) ou para os jogos marcados (**Buscar vídeos online**, que baixa direto, sem janela de seleção; só pergunta antes quando um jogo marcado já tem vídeo, e no fim lista os que não têm vídeo online);
- **Metadados:** edita o `metadata.ini` de cada jogo (`menu\metadata\X\X\X\X\metadata.ini`): nome, autor, data de lançamento, classificação etária, site, licença, descrição curta (até 120 caracteres) e descrição longa (`description.txt`). Cria o arquivo quando ele não existe e, quando existe, muda só os campos editados (comentários e outras seções ficam como estão). A data aceita `AAAA-MM-DD`, `AAAA-MM` ou `AAAA`. **Buscar online** preenche os campos com os metadados prontos deste repositório (pelo código da ROM, no idioma escolhido na ferramenta; confira e clique em Salvar) e, com os jogos marcados na lista (ou **Todos**), **Buscar metadados online** grava direto no cartão os metadados de todos eles, sem janela de seleção (só pergunta antes quando um jogo marcado já tem metadados, e no fim lista os que não têm metadados online). Também dá para clicar com o botão direito no jogo em **Meus jogos** → *Buscar metadados online*;
- **Vídeo da lista (160x120):** todo vídeo gravado pela ferramenta (em **Buscar vídeo local**, arrastando o arquivo ou em **Buscar vídeo online**) ganha automaticamente também o `boxart_front_small.bmv`, com um quarto dos dados por quadro, que o firmware usa na lista de jogos para o vídeo e o menu não travarem. A tela de detalhes do jogo continua com o vídeo 320x240, lendo um quadro inteiro por vez. Um vídeo que já estava no cartão sem a cópia pequena continua funcionando; para ganhar a cópia, basta colocar o vídeo de novo;
- **Remover todos os vídeos:** apaga de uma vez os `.bmv` e o `.wav64` de todos os jogos do cartão (as capas ficam), depois de pedir confirmação;
- **Instalar firmware:** grava o `sc64menu.n64` que vem junto da ferramenta (`tools\firmware`) na raiz do cartão, substituindo o que já estiver lá. Antes, guarda uma cópia da firmware antiga em `menu\backup` e, no fim, confere se o arquivo gravado é idêntico. Também dá para instalar outro arquivo `.n64`. **Procurar atualização online** confere nas [releases](https://github.com/Guga-Tavinho/Tavinho-SummerCart64Menu/releases) deste repositório se há uma firmware mais nova (pelo SHA-256, sem baixar nada quando o cartão já está atualizado); se houver, baixa, confere e oferece instalar no cartão;
- **Descanso de tela:** mostra as imagens de `menu\images`, adiciona novas (já convertidas para `.scimg`) e remove as que não quiser: marque as imagens (ou **Todos**) e clique em **Remover marcadas**;
- **Plano de fundo:** mostra a imagem que fica atrás do menu (`menu\cache\background.data`, a mesma que o console grava em "Definir como imagem de fundo") e troca por qualquer imagem do computador (`.png`, `.jpg`, `.bmp`, `.webp`), já ajustada para 640x480. Guarda uma cópia do plano de fundo antigo em `menu\backup` e tem a opção de mostrar a prévia escurecida, como aparece no console;
- Busca e filtros ("Sem vídeo", "Sem capa"...), barra de progresso e botão para cancelar;
- **Redes sociais:** ícones do GitHub, Instagram e YouTube no menu ao lado e na página "Como funciona" (os links ficam em `tools\MultiToolsSummerCart64Social.cs`);
- **Idioma:** Português, English ou Español, escolhido no menu ao lado (na primeira vez, segue o idioma do Windows). Os textos ficam em `tools\MultiToolsSummerCart64Lang.cs`.

Não é preciso converter nada antes: ao aplicar um vídeo, a ferramenta gera sozinha o `.bmv` (320x240, 30 fps, até 30 s) e o `.wav64`; ao aplicar uma capa, ajusta o tamanho do `.png`; ao adicionar imagens ao descanso de tela, gera os `.scimg`.

Para compilar (usa o compilador que já vem no Windows):

```text
powershell -ExecutionPolicy Bypass -File tools\build_gui.ps1
```

---

### Menu da ferramenta (versão de console)

```text
1 - Converter um vídeo (".mp4" -> ".bmv" + ".wav64")
2 - Converter vídeos em massa (".mp4" -> ".bmv" + ".wav64")
3 - Organizar arquivos convertidos na pasta metadata
4 - Consultar diretório metadata de uma ROM
5 - Converter um vídeo (".mp4" -> ".bmv")
6 - Extrair o áudio de um vídeo (".mp4" -> ".wav64")
7 - Converter uma imagem (".png" -> ".scimg")
8 - Converter imagens em massa (".png" -> ".scimg")
9 - Redimensionar uma imagem ".png" (640x480)
0 - Sair
```
---

### 1 - Converter um vídeo

Converte um único vídeo `.mp4` em:

```text
boxart_front.bmv
boxart_front.wav64
```

Padrão usado:

```text
320x240
30 fps
30 segundos
```
---

### 2 - Converter vídeos em massa

Converte vários arquivos `.mp4` de uma pasta para:

```text
.bmv
.wav64
```

Ideal para quem tem um acervo grande de vídeos dos jogos.

---

### 3 - Organizar arquivos convertidos na pasta metadata

Organiza os arquivos `.bmv` e `.wav64` na estrutura correta da pasta `metadata`.

A ferramenta lê o código interno da ROM e copia os arquivos para o diretório esperado.

Exemplo:

```text
F:\menu\metadata\N\G\E\E\boxart_front.bmv
F:\menu\metadata\N\G\E\E\boxart_front.wav64
```
---

### 4 - Consultar diretório metadata de uma ROM

Mostra qual pasta de metadata pertence a uma ROM.

Exemplo:

```text
Código interno: NGEE
Diretório esperado: F:\menu\metadata\N\G\E\E
```

Essa opção é útil para conferir manualmente onde colocar capas, vídeos e áudios.

---

### 5 - Converter um vídeo para .bmv

Converte apenas o vídeo:

```text
.mp4 -> .bmv
```

Não gera áudio.

---

### 6 - Extrair áudio para .wav64

Extrai apenas o áudio:

```text
.mp4 -> .wav64
```

Útil quando o vídeo já foi convertido antes e falta apenas o áudio.

---

### 7 - Converter uma imagem para .scimg

Converte uma única imagem:

```text
.png -> .scimg
```

O arquivo `.scimg` é usado no descanso de tela da firmware.

---

### 8 - Converter imagens em massa para .scimg

Converte várias imagens `.png` de uma pasta para `.scimg`.

Ideal para criar uma sequência de imagens para o descanso de tela.

---

### 9 - Redimensionar uma imagem .png

Redimensiona uma imagem `.png` para:

```text
640x480
```

Isso é útil para deixar a imagem compatível para usar como plano de fundo no EverDrive.

> Obs: não confunda plano de fundo com descanso de tela, plano de fundo é a imagém estatica que fica no fundo do EverDrive

---

## Estrutura recomendada no SD

Exemplo de organização:

```text
F:\
├── sc64menu.n64
└── menu\
    ├── images\
    │   ├── imagem1.scimg
    │   ├── imagem2.scimg
    │   └── imagem3.scimg
    └── metadata\
        └── N\
            └── G\
                └── E\
                    └── E\
                        ├── boxart_front.png
                        ├── boxart_front.bmv
                        ├── boxart_front_small.bmv
                        └── boxart_front.wav64
```

---

## Formatos usados

| Formato | Uso |
| --- | --- |
| `.png` | Imagens comum, plano de fundo |
| `.bmv` | Vídeo pré-convertido para preview dos jogos |
| `.wav64` | Áudio convertido dos videos |
| `.scimg` | Imagem pré-tratada para descanso de tela |
| `.n64` | Arquivo da firmware |

---

## Observações importantes

- Os vídeos devem ser `.mp4` antes da conversão para `.bmv`.
- As imagens do descanso de tela devem ser `.png` antes da conversão para `.scimg`.
- Para o descanso de tela, o recomendado são imagens em `640x480`.
- Para as previews dos jogos, o recomendado são videos em `320x240`.


---

## Créditos

Firmware personalizada por:

```text
Tavinho.games
```
