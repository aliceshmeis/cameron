CREATE SCHEMA if not exists reporting;

CREATE TABLE if not exists reporting.loan_daily_summary (
	id int8 NOT NULL GENERATED ALWAYS AS IDENTITY( INCREMENT BY 1 MINVALUE 1 MAXVALUE 9223372036854775807 START 1 CACHE 1 NO CYCLE),
	"day" int4 NOT NULL,
	"month" int4 NOT NULL,
	"year" int4 NOT NULL,
	total_lending_amount numeric(18, 2) NOT NULL DEFAULT 0,
	number_of_loans int4 NOT NULL DEFAULT 0,
	average_lending_amount numeric(18, 2) NOT NULL DEFAULT 0,
	"date" timestamp NOT NULL,
	CONSTRAINT loan_daily_summary_pkey PRIMARY KEY (id)
);


CREATE TABLE if not exists reporting.loan_daily_summary_param (
	id int8 NOT NULL GENERATED ALWAYS AS IDENTITY,
	last_processed_client_account_id int8 NOT NULL DEFAULT 0,
	CONSTRAINT loan_daily_summary_param_pk PRIMARY KEY (id)
);