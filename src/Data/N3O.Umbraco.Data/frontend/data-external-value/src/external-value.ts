import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { css, customElement, html, property } from '@umbraco-cms/backoffice/external/lit';
import type { UmbPropertyEditorUiElement } from '@umbraco-cms/backoffice/property-editor';

const elementName = 'n3o-external-value';

@customElement(elementName)
export class N3oExternalValueElement extends UmbLitElement implements UmbPropertyEditorUiElement {
    @property({ attribute: false }) value?: string;

    override render() {
        return html`<span>${this.value ?? '—'}</span>`;
    }

    static override styles = css`
        :host {
            display: block;
        }
    `;
}

export default N3oExternalValueElement;

declare global {
    interface HTMLElementTagNameMap {
        [elementName]: N3oExternalValueElement;
    }
}
