# Tavinho SummerCart64Menu

Firmware personalizada para Nintendo 64 baseada no projeto **N64FlashcartMenu**, com foco no **SummerCart64** e melhorias voltadas para capas, vídeos, áudio, descanso de tela, idiomas e ferramentas de conversão para usuários finais.

Firmware by: **Tavinho.games**

Siga no Instagram: **[@tavinho.games](https://instagram.com/tavinho.games)**  
Inscreva-se no canal: **[youtube.com/@tavinho-games](https://youtube.com/@tavinho-games)**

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

### Menu da ferramenta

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
