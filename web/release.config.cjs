// semantic-release du web. La plateforme de release dépend de la CI qui le lance : GitLab, source de
// vérité, ou GitHub Actions jusqu'à la bascule de la migration. Les fichiers Electron (construits avant,
// dans dist/) sont joints à la release ; sur GitLab, en paquet générique, sans label (le label deviendrait
// le nom du fichier, et un nom avec espace est refusé).
const onGitLab = process.env.GITLAB_CI === 'true'
const electronFiles = ['dist/*.exe', 'dist/*.exe.blockmap', 'dist/*.AppImage', 'dist/latest.yml', 'dist/latest-linux.yml']

module.exports = {
  branches: ['master'],
  ...(onGitLab ? { repositoryUrl: 'https://gitlab.huiitre.fr/tools/tools-app.git' } : {}),
  plugins: [
    ['@semantic-release/commit-analyzer', { preset: 'conventionalcommits' }],
    ['@semantic-release/release-notes-generator', { preset: 'conventionalcommits' }],
    onGitLab
      ? ['@semantic-release/gitlab', { assets: electronFiles.map((path) => ({ path, target: 'generic_package' })) }]
      : [
          '@semantic-release/github',
          {
            assets: electronFiles.map((path) => ({ path })),
            successComment: false,
            failComment: false,
            releasedLabels: false,
          },
        ],
  ],
}
