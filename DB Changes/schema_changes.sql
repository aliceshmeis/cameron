
/* -----------------Date: 02-09-2025----------------- */


CREATE OR REPLACE FUNCTION catalog.ufn_v1_has_litigated_loan(p_msisdn varchar)
 RETURNS TABLE(msisdn varchar)
 LANGUAGE plpgsql
AS $function$
BEGIN
    RETURN QUERY
	SELECT ld.msisdn
		FROM momokash.loan_data ld
		LEFT JOIN momokash.refund_data rd 
		    ON ld.loan_id = rd.loan_id
		WHERE ld.msisdn = p_msisdn
		GROUP BY ld.loan_id, ld.msisdn, ld.loan_amount, ld.loan_date
		HAVING (MAX(rd.date) - ld.loan_date) >= 90
		   AND COALESCE(SUM(rd.amount), 0) >= ld.loan_amount * 1.075;
END;
$function$
;



CREATE OR REPLACE FUNCTION catalog.ufn_v1_has_pending_loan(p_msisdn varchar)
 RETURNS TABLE(msisdn varchar)
 LANGUAGE plpgsql
AS $function$
BEGIN
    RETURN QUERY
    SELECT DISTINCT ld.msisdn
		FROM momokash.loan_data ld
		LEFT JOIN momokash.refund_data rd 
		    ON ld.loan_id = rd.loan_id
		WHERE ld.msisdn = p_msisdn
		GROUP BY ld.loan_id, ld.msisdn, ld.loan_amount, ld.loan_date
		HAVING COALESCE(SUM(rd.amount), 0) < ld.loan_amount * 1.075;
END;
$function$
;