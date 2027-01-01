import { n3oPluginConfig } from '@repo/build-config';

export default n3oPluginConfig({
    entries: {
        'N3O.Umbraco.Cloud.Platforms.Projects.Info/project-info-app': 'src/project-info-app.ts',
    },
    outDir: 'dist',
    additionalExternals: ['@n3oltd/backoffice-core'],
});
