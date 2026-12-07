# SpatialSense

Primeira entrega em desenvolvimento: Scanner 3D Android com Unity 6, AR Foundation e Google ARCore.

## Compilação automatizada

O workflow `.github/workflows/android-apk.yml` compila o APK e publica o artefato `SpatialSense-Android`.

Antes da primeira execução, configure em **Settings → Secrets and variables → Actions**:
- `UNITY_LICENSE`: conteúdo integral de um arquivo de licença Unity Personal (.ulf) válido para CI.
- `UNITY_EMAIL`: e-mail da conta Unity.
- `UNITY_PASSWORD`: senha da conta Unity.

Não coloque licenças, senhas ou tokens no repositório. A licença deve ser obtida na conta Unity do proprietário.

Depois, abra **Actions → SpatialSense Android APK → Run workflow**. O APK compilado ficará disponível em Artifacts por 30 dias.

## Ambiente previsto
- Unity 6000.0.40f1
- AR Foundation 6.2.1
- ARCore XR Plugin 6.2.1
- Android ARM64 / IL2CPP / APK

## Compatibilidade
A disponibilidade do ARCore no Redmi Note 12 5G precisa ser confirmada no aparelho. O sucesso da compilação não garante suporte ao ARCore.
