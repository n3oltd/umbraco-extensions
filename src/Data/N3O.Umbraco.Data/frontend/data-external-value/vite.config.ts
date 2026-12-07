import { n3oPluginConfig } from '@repo/build-config';

export default n3oPluginConfig({
    entries: {
        'N3O.Umbraco.Data.ExternalValue/external-value': 'src/external-value.ts',
    },
    outDir: 'dist',
    additionalExternals: ['@n3oltd/backoffice-core'],
});
