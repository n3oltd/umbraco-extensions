import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { css, customElement, html, state } from '@umbraco-cms/backoffice/external/lit';
import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/document';
import { UMB_PROPERTY_CONTEXT } from '@umbraco-cms/backoffice/property';
import type { UmbPropertyEditorUiElement } from '@umbraco-cms/backoffice/property-editor';
import { UmbAuthFetchMixin } from '@n3oltd/backoffice-core';
import type { AuthFetch } from '@n3oltd/backoffice-core';

interface ExternalValueRes {
    alias: string;
    text: string | null;
}

interface LoadedDocument {
    unique: string;
}

let current: { document: LoadedDocument; request: Promise<ExternalValueRes[]> } | undefined;

function getExternalValues(authFetch: AuthFetch, document: LoadedDocument): Promise<ExternalValueRes[]> {
    if (current?.document !== document) {
        const request = authFetch(`/umbraco/backoffice/api/ExternalValues/${document.unique}`, {
            headers: { Accept: 'application/json' },
        }).then(async (res) => {
            if (res.status === 404) {
                return [];
            }

            if (!res.ok) {
                throw new Error(`External values request failed with ${res.status}`);
            }

            return (await res.json()) as ExternalValueRes[];
        });

        request.catch(() => {
            if (current?.request === request) {
                current = undefined;
            }
        });

        current = { document, request };
    }

    return current.request;
}

const elementName = 'n3o-external-value';

@customElement(elementName)
export class N3oExternalValueElement
    extends UmbAuthFetchMixin(UmbLitElement)
    implements UmbPropertyEditorUiElement
{
    @state() private _hasError = false;
    @state() private _isLoaded = false;
    @state() private _text: string | undefined;

    #alias: string | undefined;
    #document: LoadedDocument | undefined;

    constructor() {
        super();

        this.consumeContext(UMB_PROPERTY_CONTEXT, (context) => {
            this.observe(context?.alias, (alias) => {
                this.#alias = alias ?? undefined;

                void this.#load();
            });
        });

        this.consumeContext(UMB_DOCUMENT_WORKSPACE_CONTEXT, (context) => {
            this.observe(context?.persistedData, (document) => {
                this.#document = document ?? undefined;

                void this.#load();
            });
        });
    }

    authFetchChanged(_authFetch: AuthFetch | null): void {
        void this.#load();
    }

    async #load(): Promise<void> {
        if (!this.authFetch || !this.#alias || !this.#document) {
            return;
        }

        try {
            const values = await getExternalValues(this.authFetch, this.#document);

            this._text = values.find((x) => x.alias === this.#alias)?.text ?? undefined;
            this._hasError = false;
        } catch {
            this._text = undefined;
            this._hasError = true;
        }

        this._isLoaded = true;
    }

    override render() {
        if (this._hasError) {
            return html`<span class="error">The external value could not be loaded.</span>`;
        }

        if (!this._isLoaded) {
            return html``;
        }

        return html`<span>${this._text ?? '—'}</span>`;
    }

    static override styles = css`
        :host {
            display: block;
        }

        .error {
            color: var(--uui-color-danger);
        }
    `;
}

export default N3oExternalValueElement;

declare global {
    interface HTMLElementTagNameMap {
        [elementName]: N3oExternalValueElement;
    }
}
