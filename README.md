# Gravador77 🎥

**Gravador de tela simples, leve e gratuito para Windows, desenvolvido em C# e FFmpeg.**

O **Gravador77** nasceu de uma ideia prática: gravar a tela ou partidas de jogos sem precisar configurar um programa complexo. Seu objetivo é oferecer controles diretos, opções essenciais de qualidade e arquivos salvos no computador, sem transmissão ou envio pela internet.

> **Estado do projeto:** versão inicial/experimental. O código está disponível para estudo, colaboração e testes. A compilação e o funcionamento em diferentes computadores Windows ainda precisam de validação.

## ✨ Recursos da versão inicial

- **F6** para iniciar uma gravação e **F7** para finalizar, quando os atalhos estiverem disponíveis.
- Seleção do monitor a ser capturado.
- Resoluções **720p, 1080p ou original**.
- Opções de **15, 30 ou 60 FPS** (a taxa efetiva depende do hardware e da captura).
- Codificação **H.264**, com tentativa de usar aceleração por GPU quando disponível e alternativa por CPU.
- Escolha da pasta de destino, com nomes de arquivo únicos.
- Gravação intermediária em **MKV**, com opção de converter para **MP4** ao finalizar.
- Captura opcional de microfone ou outro dispositivo de áudio reconhecido pelo FFmpeg/DirectShow.

## 🚀 Como usar no Windows

1. Baixe os arquivos do repositório e mantenha `Gravador77.bat`, `Gravador77.ps1` e `Gravador77.cs` na mesma pasta.
2. Prepare o **FFmpeg**. Use `Instalar_FFmpeg.bat` ou disponibilize `ffmpeg.exe` em um local reconhecido pelo programa.
3. Execute **`Gravador77.bat`**. O script PowerShell compila o código C# com o .NET Framework disponível no Windows e abre a interface.
4. Selecione monitor, resolução, FPS, codificador e pasta de saída.
5. Pressione **F6** para iniciar e **F7** para finalizar. Também há controles na interface.

**Requisitos:** Windows com PowerShell, .NET Framework compatível e FFmpeg para Windows com suporte aos componentes usados pela captura (incluindo `gdigrab`, `dshow` e `libx264` quando necessário). O projeto não exige Python ou OBS.

## 📁 Arquivos do projeto

| Arquivo | Função |
| --- | --- |
| `Gravador77.cs` | Interface e lógica do gravador em C# (Windows Forms). |
| `Gravador77.ps1` | Compila e inicia o aplicativo pelo PowerShell. |
| `Gravador77.bat` | Atalho para iniciar o PowerShell e o programa. |
| `Instalar_FFmpeg.bat` | Automatiza o preparo do FFmpeg no Windows. |
| `LEIA-ME.txt` | Orientações complementares incluídas na versão inicial. |

## 🎮 Gravação de jogos: observações

O objetivo inclui gravar jogos, mas o desempenho real depende do computador, do modo de exibição do jogo, do codificador e da carga do sistema. Esta versão utiliza captura do monitor: não se trata de uma integração dedicada com o motor gráfico do jogo. Caso haja tela preta ou lentidão, experimente modo janela/sem bordas, **720p a 30 FPS** e ajuste o codificador.

**Áudio interno:** somente será capturado caso haja um dispositivo apropriado disponível, como *Stereo Mix/Mixagem Estéreo*. A ausência desse dispositivo não impede a gravação de vídeo sem áudio.

## 🤝 Contribuições e próximos passos

São bem-vindos relatos de problemas, propostas de melhoria e contribuições com código. Algumas melhorias desejadas:

- Gerar um **executável independente com ícone** e distribuição simplificada.
- Facilitar a configuração do FFmpeg e a detecção de dispositivos de áudio.
- Melhorar a eficiência de captura, a compatibilidade com jogos e o tratamento de erros.
- Adicionar instruções de compilação e testes automatizados.

## 👨‍💻 Créditos

Projeto **Gravador77**, publicado por [BrunoEdu77](https://github.com/BrunoEdu77), com apoio do ChatGPT no desenvolvimento inicial.

**Dependência externa:** [FFmpeg](https://ffmpeg.org/) — projeto independente, sujeito às suas próprias licenças. O código-fonte do Gravador77 ainda não tem uma licença de distribuição definida; isso deve ser resolvido antes de declarar formalmente o projeto como *open source*.
