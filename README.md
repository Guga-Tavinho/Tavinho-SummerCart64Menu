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
