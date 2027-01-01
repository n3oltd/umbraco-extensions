import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { html, css, customElement, state } from '@umbraco-cms/backoffice/external/lit';
import { UMB_DOCUMENT_WORKSPACE_CONTEXT } from '@umbraco-cms/backoffice/document';
import { UmbAuthFetchMixin } from '@n3oltd/backoffice-core';
import type { AuthFetch } from '@n3oltd/backoffice-core';

interface ProjectFundDimensionRes {
    dimension: string;
    value: string;
}

interface ProjectDonationButtonRes {
    fundDimensions: ProjectFundDimensionRes[] | null;
    offered: string | null;
    places: string | null;
    price: string | null;
    priceSource: string | null;
    scheme: string | null;
    status: string | null;
}

const elementName = 'n3o-project-info-app';

@customElement(elementName)
export class N3oProjectInfoAppElement extends UmbAuthFetchMixin(UmbLitElement) {
    @state() private _donationButton: ProjectDonationButtonRes | null = null;
    @state() private _hasFailed = false;

    #unique: string | null | undefined;

    constructor() {
        super();

        this.consumeContext(UMB_DOCUMENT_WORKSPACE_CONTEXT, (context) => {
            this.observe(context?.unique, (unique) => {
                this.#unique = unique;

                void this.#loadDonationButton();
            });
        });
    }

    authFetchChanged(_authFetch: AuthFetch | null): void {
        void this.#loadDonationButton();
    }

    async #loadDonationButton(): Promise<void> {
        if (!this.authFetch || !this.#unique) {
            return;
        }

        try {
            const res = await this.authFetch(
                `/umbraco/backoffice/api/ProjectsBackOffice/donationButton/${this.#unique}`,
                { headers: { Accept: 'application/json' } },
            );

            if (!res.ok) {
                throw new Error(`${res.status} ${res.statusText}`);
            }

            this._donationButton = (await res.json()) as ProjectDonationButtonRes;
            this._hasFailed = false;
        } catch (error) {
            this._donationButton = null;
            this._hasFailed = true;

            console.error('[ProjectInfo] Failed to load the donation button details:', error);
        }
    }

    override render() {
        if (this._hasFailed) {
            return html`
                <umb-workspace-info-app-layout headline="Donation button">
                    <div class="row" role="alert">
                        <span class="value">The donation button details could not be loaded</span>
                    </div>
                </umb-workspace-info-app-layout>
            `;
        }

        if (!this._donationButton) {
            return html``;
        }

        const donationButton = this._donationButton;

        return html`
            <umb-workspace-info-app-layout headline="Donation button">
                ${donationButton.offered ? this.#renderRow('Offered', donationButton.offered) : ''}
                ${donationButton.scheme ? this.#renderRow('Gives to', donationButton.scheme) : ''}
                ${(donationButton.fundDimensions ?? []).map((x) => this.#renderRow(x.dimension, x.value))}
                ${donationButton.price ? this.#renderRow('Price', donationButton.price) : ''}
                ${donationButton.priceSource ? this.#renderRow('Price set by', donationButton.priceSource) : ''}
                ${donationButton.status ? this.#renderRow('Status', donationButton.status) : ''}
                ${donationButton.places ? this.#renderRow('Places left', donationButton.places) : ''}
            </umb-workspace-info-app-layout>
        `;
    }

    #renderRow(label: string, value: string) {
        return html`
            <div class="row">
                <span class="label">${label}</span>
                <span class="value">${value}</span>
            </div>
        `;
    }

    static override styles = css`
        :host { display: block; }

        .row {
            display: flex;
            align-items: baseline;
            gap: var(--uui-size-space-3, 8px);
            padding-block: var(--uui-size-space-4);
            padding-inline: var(--uui-size-space-5);
            font-size: 0.8125rem;
        }

        .label {
            flex-shrink: 0;
            inline-size: 96px;
            color: var(--uui-color-text-alt);
            font-weight: 600;
            overflow-wrap: anywhere;
        }

        .value {
            flex: 1;
            overflow-wrap: anywhere;
        }
    `;
}

export default N3oProjectInfoAppElement;

declare global {
    interface HTMLElementTagNameMap {
        [elementName]: N3oProjectInfoAppElement;
    }
}
